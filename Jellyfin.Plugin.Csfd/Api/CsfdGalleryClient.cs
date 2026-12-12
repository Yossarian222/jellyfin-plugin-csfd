using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Csfd.Api;

/// <summary>Jedna fotka z galérie ČSFD: adresa obrázka, druh (Z filmu, Z nakrúcania…) a ľudia v popise.</summary>
public sealed class CsfdGalleryPhoto
{
    /// <summary>Adresa obrázka (https, najväčší náhľad, aký ČSFD ponúka).</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>Druh fotky z popisu obrázka, napr. „Z filmu“, „Z nakrúcania“, „Promo“; prázdny, ak chýba.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Ľudia uvedení v popise fotky (tvorcovia ČSFD) v poradí z ČSFD.</summary>
    public List<CsfdGalleryPerson> People { get; set; } = new();

    /// <summary>Copyright z ČSFD, napr. „Fotka © 1994 Paramount Pictures“.</summary>
    public string Copyright { get; set; } = string.Empty;
}

/// <summary>Človek v popise fotky.</summary>
public sealed class CsfdGalleryPerson
{
    /// <summary>ČSFD ID tvorcu.</summary>
    public int Id { get; set; }

    /// <summary>Meno.</summary>
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// Galéria filmu zo stránky csfd.sk/film/{id}/galeria/ s menami ľudí na fotkách (sidecar csfd-api ju nemá).
/// Rovnaké správanie ako <see cref="CsfdTriviaClient"/>: poctivé bot UA, 1 s medzi požiadavkami, disková cache.
/// </summary>
public sealed class CsfdGalleryClient
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromDays(30);

    /// <summary>Strop strán galérie na jedno stiahnutie (ČSFD má cca 20 fotiek na stranu).</summary>
    internal const int MaxPages = 5;

    private static readonly Lazy<HttpClient> SharedHttp = new(() => CsfdTvTipsClient.CreateHttpClient(asBot: true));

    private static readonly Regex ImgRx = new(@"<img\s[^>]*src=""([^""]+)""[^>]*alt=""([^""]*)""", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex PersonRx = new(@"<a href=""/tvorca/(\d+)-[^""]*"">([^<]+)</a>", RegexOptions.Compiled);
    private static readonly Regex CopyrightRx = new(@"<p class=""p-box-copyright"">([^<]*)</p>", RegexOptions.Compiled);
    private static readonly Regex SizeRx = new(@"/cache/resized/w\d+/", RegexOptions.Compiled);

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly ConcurrentDictionary<(int, int), (DateTime At, List<CsfdGalleryPhoto> Photos)> Memory = new();
    private static DateTime _lastRequestAt = DateTime.MinValue;

    private readonly ILogger<CsfdGalleryClient> _logger;

    public CsfdGalleryClient(ILogger<CsfdGalleryClient> logger)
    {
        _logger = logger;
    }

    /// <summary>Fotky z prvých <paramref name="pages"/> strán galérie; prázdny zoznam, ak galéria nie je alebo ČSFD neodpovedá.</summary>
    public async Task<IReadOnlyList<CsfdGalleryPhoto>> GetGalleryAsync(int csfdId, int pages, CancellationToken cancellationToken)
    {
        pages = Math.Clamp(pages, 1, MaxPages);
        if (Memory.TryGetValue((csfdId, pages), out var hit) && DateTime.UtcNow - hit.At < CacheTtl)
        {
            return hit.Photos;
        }

        await Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var cacheFile = CacheFile(csfdId, pages);
            if (cacheFile is not null && File.Exists(cacheFile) && DateTime.UtcNow - File.GetLastWriteTimeUtc(cacheFile) < CacheTtl)
            {
                try
                {
                    var cached = JsonSerializer.Deserialize<List<CsfdGalleryPhoto>>(await File.ReadAllTextAsync(cacheFile, cancellationToken).ConfigureAwait(false));
                    if (cached is not null)
                    {
                        Memory[(csfdId, pages)] = (File.GetLastWriteTimeUtc(cacheFile), cached);
                        return cached;
                    }
                }
                catch (JsonException)
                {
                    // Poškodený súbor = ako keby nebol.
                }
            }

            var photos = new List<CsfdGalleryPhoto>();
            for (var page = 1; page <= pages; page++)
            {
                var path = page == 1 ? $"/film/{csfdId}/galeria/" : $"/film/{csfdId}/galeria/?page={page}";
                var html = await GetPoliteAsync(path, cancellationToken).ConfigureAwait(false);
                if (html is null)
                {
                    // Zlyhanie siete alebo Anubis: necacheujeme, nech sa to nabudúce skúsi znova.
                    return photos;
                }

                var found = ParseGallery(html);
                photos.AddRange(found);
                if (found.Count == 0 || !html.Contains($"page={page + 1}", StringComparison.Ordinal))
                {
                    break;
                }
            }

            Memory[(csfdId, pages)] = (DateTime.UtcNow, photos);
            if (cacheFile is not null)
            {
                var tmp = cacheFile + ".tmp";
                await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(photos), cancellationToken).ConfigureAwait(false);
                File.Move(tmp, cacheFile, overwrite: true);
            }

            return photos;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "ČSFD galéria {Id}: načítanie zlyhalo", csfdId);
            return Array.Empty<CsfdGalleryPhoto>();
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>Vytiahne fotky zo stránky galérie (obrázok, druh z alt textu, ľudia z popisu, copyright).</summary>
    internal static List<CsfdGalleryPhoto> ParseGallery(string html)
    {
        var photos = new List<CsfdGalleryPhoto>();
        foreach (var block in html.Split("<div class=\"gallery-item\">", StringSplitOptions.None)[1..])
        {
            var img = ImgRx.Match(block);
            if (!img.Success)
            {
                continue;
            }

            var url = img.Groups[1].Value;
            if (url.StartsWith("//", StringComparison.Ordinal))
            {
                url = "https:" + url;
            }

            // Väčší náhľad: ČSFD ponúka rovnaký obrázok vo viacerých šírkach.
            url = SizeRx.Replace(url, "/cache/resized/w1326/");

            // Alt: „Názov - Druh - Mená“. Druh je druhý úsek.
            var alt = WebUtility.HtmlDecode(img.Groups[2].Value);
            var parts = alt.Split(" - ");
            var photo = new CsfdGalleryPhoto
            {
                Url = url,
                Kind = parts.Length >= 2 ? parts[1].Trim() : string.Empty,
                Copyright = WebUtility.HtmlDecode(CopyrightRx.Match(block).Groups[1].Value).Trim()
            };

            var caption = block.IndexOf("<figcaption>", StringComparison.Ordinal);
            if (caption >= 0)
            {
                var end = block.IndexOf("</figcaption>", caption, StringComparison.Ordinal);
                var text = end < 0 ? block[caption..] : block[caption..end];
                foreach (Match m in PersonRx.Matches(text))
                {
                    photo.People.Add(new CsfdGalleryPerson { Id = int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), Name = WebUtility.HtmlDecode(m.Groups[2].Value).Trim() });
                }
            }

            photos.Add(photo);
        }

        return photos;
    }

    private async Task<string?> GetPoliteAsync(string path, CancellationToken cancellationToken)
    {
        var wait = _lastRequestAt + CsfdTriviaClient.MinRequestGap - DateTime.UtcNow;
        if (wait > TimeSpan.Zero)
        {
            await Task.Delay(wait, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            return await CsfdTvTipsClient.GetPageAsync(SharedHttp.Value, path, _logger, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return string.Empty;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("ČSFD galéria {Path}: stránka sa nepodarila načítať: {Error}", path, ex.Message);
            return null;
        }
        finally
        {
            _lastRequestAt = DateTime.UtcNow;
        }
    }

    private static string? CacheFile(int csfdId, int pages)
    {
        var dataFolder = Plugin.Instance?.DataFolderPath;
        if (string.IsNullOrEmpty(dataFolder))
        {
            return null;
        }

        var dir = Path.Combine(dataFolder, "cache", "gallery");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, $"{csfdId}-{pages}.json");
    }
}
