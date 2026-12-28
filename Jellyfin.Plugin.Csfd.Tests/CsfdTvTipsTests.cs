using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Jellyfin.Plugin.Csfd.Api;
using Xunit;

namespace Jellyfin.Plugin.Csfd.Tests;

public class CsfdTvTipsTests
{
    private const string Html = """
        <article class="article article-poster-78 updated-article-poster-78">
        <h3 class="film-title-ellipsis"><a href="/film/758862-john-wick-kapitola-4/prehled/" class="film-title-name">John Wick: Kapitola 4</a><span class="film-title-info"><span class="bullet"></span><span class="info">2023</span></span></h3>
        <div class="tv-times"><p>dnes <strong>00:25 - 04:10</strong> na
        <a href="/televize/program/?schedule=1" class="tv-label-btn"><img src="x.png" alt="Nova Cinema"> Nova Cinema</a></p></div>
        </article>
        <article class="article article-poster-78 updated-article-poster-78">
        <h3><a href="/film/11213-twister/prehled/" class="film-title-name">Twister</a><span class="info">1996</span></h3>
        </article>
        """;

    [Fact]
    public void ParseTips_ReadsIdTitleYearTimeChannel()
    {
        var tips = CsfdTvTipsClient.ParseTips(Html);

        Assert.Equal(2, tips.Count);
        Assert.Equal(new CsfdTvTip(758862, "John Wick: Kapitola 4", 2023, "00:25 - 04:10", "Nova Cinema"), tips[0]);
        Assert.Equal(11213, tips[1].CsfdId);
        Assert.Null(tips[1].Time);
    }

    [Fact]
    public void ParseTips_ReadsThumbnailFromFigurePreferringLargestSrcset()
    {
        const string page = """
            <article class="article article-poster-78 updated-article-poster-78">
            <figure class="article-img"><a href="/film/2294-vykupenie-z-veznice-shawshank/prehlad/" title="Vykúpenie z väznice Shawshank">
            <img src="//image.pmgstatic.com/cache/resized/w78/files/images/film/posters/162/645/162645_e1ef5a.jpg"
                 srcset="//image.pmgstatic.com/cache/resized/w156/files/images/film/posters/162/645/162645_e1ef5a.jpg 2x, //image.pmgstatic.com/cache/resized/w234/files/images/film/posters/162/645/162645_e1ef5a.jpg 3x"
                 alt="Vykúpenie z väznice Shawshank" width="78"></a></figure>
            <div class="article-content">
            <h3><a href="/film/2294-vykupenie-z-veznice-shawshank/prehlad/" class="film-title-name">Vykúpenie z väznice Shawshank</a><span class="info">1994</span></h3>
            <div class="tv-times"><p>dnes <strong>20:30</strong> na
            <a href="/televizia/program/?schedule=2" class="tv-label-btn"><img src="//image.pmgstatic.com/files/images/tv/logo.png" alt="JOJ Cinema"> JOJ Cinema</a></p></div>
            </div></article>
            <article class="article article-poster-78">
            <figure class="article-img"><a href="/film/9499-dvanact-rozhnevanych-muzu/prehlad/"><img src="//image.pmgstatic.com/cache/resized/w78/files/images/film/posters/158/000/158000_aa.jpg" alt=""></a></figure>
            <h3><a href="/film/9499-dvanact-rozhnevanych-muzu/prehlad/" class="film-title-name">12 rozhnevaných mužov</a><span class="info">1957</span></h3>
            </article>
            <article class="article article-poster-78">
            <figure class="article-img"><a href="/film/1-x/prehlad/"><img src="//simg.csfd.cz/assets/b/images/poster-free.png" alt=""></a></figure>
            <h3><a href="/film/1-x/prehlad/" class="film-title-name">Bez plagátu</a></h3>
            </article>
            """;

        var tips = CsfdTvTipsClient.ParseTips(page);

        Assert.Equal(3, tips.Count);
        Assert.Equal("https://image.pmgstatic.com/cache/resized/w234/files/images/film/posters/162/645/162645_e1ef5a.jpg", tips[0].Thumbnail);
        Assert.Equal("JOJ Cinema", tips[0].Channel);
        Assert.Equal("https://image.pmgstatic.com/cache/resized/w78/files/images/film/posters/158/000/158000_aa.jpg", tips[1].Thumbnail);
        Assert.Null(tips[2].Thumbnail);
    }

    [Fact]
    public void ParseThumbnail_IgnoresChannelLogoWithoutFigure()
    {
        Assert.Null(CsfdTvTipsClient.ParseThumbnail("""<a class="tv-label-btn"><img src="//image.pmgstatic.com/tv/logo.png" alt="Nova"></a>"""));
    }

    [Fact]
    public void ParseTips_KeepsFirstOccurrenceOfFilmOnMoreChannels()
    {
        var tips = CsfdTvTipsClient.ParseTips(Html + Html);

        Assert.Equal(2, tips.Count);
    }

    [Fact]
    public void Rankings_ParsePositionAndId()
    {
        const string page = """
            <article id="highlight-792366"><figure class="article-img">
            		<span class="position">
            			100
            		</span>
            		<a href="/film/792366-spider-man-cez-paralelne-svety/prehlad/" title="x">
            <article><figure><span class="position">1.</span>
            <a href="/film/2294-vykupenie-z-veznice-shawshank/prehlad/">
            """;
        var ranks = new Dictionary<int, int>();

        CsfdRankingsClient.ParseInto(page, ranks);

        Assert.Equal(100, ranks[792366]);
        Assert.Equal(1, ranks[2294]);
    }

    [Fact]
    public void Account_ParsesRatingsRows()
    {
        const string page = """
            <tr><td class="name"><h3><a href="/film/708117-1917/prehlad/" class="film-title-name">1917</a></h3></td>
            <td class="star-rating-only"><span class="star-rating"><span class="stars stars-4"></span></span></td></tr>
            <tr><td class="name"><h3><a href="/film/1654643-stuart/prehlad/">Stuart</a></h3></td>
            <td class="star-rating-only"><span class="star-rating"><span class="stars trash"></span></span></td></tr>
            """;
        var ratings = new Dictionary<int, double>();

        CsfdAccountClient.ParseRatingsInto(page, ratings);

        Assert.Equal(4, ratings[708117]);
        Assert.Equal(0, ratings[1654643]);
    }

    [Theory]
    [InlineData("stars-4", 4.0)]
    [InlineData("stars-3 stars-half", 3.5)]
    [InlineData("stars-half stars-3", 3.5)]
    [InlineData("stars-0 stars-half", 0.5)]
    [InlineData("trash", 0.0)]
    [InlineData("stars-0-withtrash", null)]
    public void Account_ParsesHalfStars(string classes, double? expected)
    {
        var page = $"""
            <tr><td class="name"><h3><a href="/film/300489-vlada/prehled/" class="film-title-name">Vláda</a></h3></td>
            <td class="star-rating-only"><span class="star-rating"><span class="stars {classes}"><span class="star-half"></span></span></span></td></tr>
            """;
        var ratings = new Dictionary<int, double>();

        CsfdAccountClient.ParseRatingsInto(page, ratings);

        Assert.Equal(expected, ratings.TryGetValue(300489, out var stars) ? stars : null);
    }

    [Theory]
    [InlineData(0.0, true, 0)]
    [InlineData(0.5, true, 10)]
    [InlineData(3.5, true, 70)]
    [InlineData(5.0, true, 100)]
    [InlineData(3.3, false, 70)]
    [InlineData(5.5, false, 100)]
    [InlineData(-1.0, false, 0)]
    public void Account_ValidatesAndConvertsStars(double stars, bool valid, int rating100)
    {
        Assert.Equal(valid, CsfdAccountClient.IsValidStars(stars));
        Assert.Equal(rating100, CsfdAccountClient.ToRating100(stars));
    }

    [Fact]
    public void Account_WholeStarsStayIntegersInJson()
        => Assert.Equal("""{"1":4,"2":3.5}""", System.Text.Json.JsonSerializer.Serialize(new Dictionary<int, double> { [1] = 4, [2] = 3.5 }));

    [Fact]
    public void Account_FindsHalfStarLink()
    {
        const string page = """
            <span class="stars-rating"> <a class="star star-70 star-left" href="#close-dropdown" data-rating="70"></a>
            <a class="star star-80 star-right" href="/film/1/?rating=80&amp;do=rate" data-rating="80"></a> </span>
            """;

        Assert.Equal("#close-dropdown", CsfdAccountClient.FindStarHref(page, 70));
        Assert.Equal("/film/1/?rating=80&do=rate", CsfdAccountClient.FindStarHref(page, 80));
    }

    [Fact]
    public void Account_ParsesSeasonAndEpisodeRatingsWithOwnIds()
    {
        // Riadky z /uzivatel/…/hodnoceni/: série a epizódy majú vnorenú adresu /film/{seriál}/{séria|epizóda}/.
        const string page = """
            <tr><td class="name"><h3 class="film-title-inline"><a href="/film/1595741-studio/1596162-serie-1/prehled/" class="film-title-name">Studio - Série 1</a><span class="film-title-info"><span class="info">série</span> <span class="info">(S01)</span></span></h3></td>
            <td class="star-rating-only"><span class="star-rating"><span class="stars stars-3"></span></span></td></tr>
            <tr><td class="name"><h3 class="film-title-inline"><a href="/film/1595741-studio/1596181-zlate-globy/prehled/" class="film-title-name">Studio - Zlaté glóby</a><span class="film-title-info"><span class="info">epizoda</span> <span class="info">(S01E08)</span></span></h3></td>
            <td class="star-rating-only"><span class="star-rating"><span class="stars stars-5"></span></span></td></tr>
            <tr><td class="name"><h3 class="film-title-inline"><a href="/film/1595741-studio/prehled/" class="film-title-name">Studio</a><span class="film-title-info"><span class="info">seriál</span></span></h3></td>
            <td class="star-rating-only"><span class="star-rating"><span class="stars stars-4"></span></span></td></tr>
            <tr><td class="name"><h3><a href="https://www.csfd.sk/film/72489-simpsonovi/474220-mluvici-hlava/">Mluvící hlava</a></h3></td>
            <td class="star-rating-only"><span class="star-rating"><span class="stars trash"></span></span></td></tr>
            <tr><td class="name"><h3><a href="/film/123-2001-vesmirna-odysea/prehlad/">2001</a></h3></td>
            <td class="star-rating-only"><span class="star-rating"><span class="stars stars-2"></span></span></td></tr>
            """;
        var ratings = new Dictionary<int, double>();

        CsfdAccountClient.ParseRatingsInto(page, ratings);

        Assert.Equal(3, ratings[1596162]);
        Assert.Equal(5, ratings[1596181]);
        Assert.Equal(4, ratings[1595741]);
        Assert.Equal(0, ratings[474220]);
        Assert.Equal(2, ratings[123]);
        Assert.False(ratings.ContainsKey(72489));
        Assert.Equal(5, ratings.Count);
    }

    [Fact]
    public void Account_FindsStarLinkOnSeasonPage()
    {
        // Stránka série/epizódy má rovnaký blok hviezd ako film.
        const string page = """
            <link rel="canonical" href="https://www.csfd.cz/film/72489-simpsonovi/474212-serie-1/prehled/">
            <span class="stars-rating"> <a class="star star-60" href="#close-dropdown" data-rating="60"></a>
            <a class="star star-80" href="/film/72489-simpsonovi/474212-serie-1/prehled/?rating=80&amp;do=rate" data-rating="80"></a> </span>
            """;

        Assert.Equal("#close-dropdown", CsfdAccountClient.FindStarHref(page, 60));
        Assert.Equal("/film/72489-simpsonovi/474212-serie-1/prehled/?rating=80&do=rate", CsfdAccountClient.FindStarHref(page, 80));
    }

    [Fact]
    public void Account_FindsStarLink()
    {
        const string page = """
            <span class="stars-rating"> <a class="star star-0" href="/film/1/?rating=0&amp;do=rate" data-rating="0"></a>
            <a class="star star-80" href="/film/1/?rating=80&amp;do=rate" data-rating="80"></a> </span>
            """;

        Assert.Equal("/film/1/?rating=80&do=rate", CsfdAccountClient.FindStarHref(page, 80));
        Assert.Null(CsfdAccountClient.FindStarHref(page, 60));
    }

    [Theory]
    [InlineData(0, "ZN")]
    [InlineData(20, "ZwN")]
    [InlineData(40, "AQN")]
    [InlineData(60, "AwN")]
    [InlineData(70, "AmN")]
    [InlineData(100, "ZGNj")]
    public void Account_EncodesRatingLikeCsfd(int rating100, string expected)
        => Assert.Equal(expected, CsfdAccountClient.EncodeValue(rating100));

    [Fact]
    public void Account_FindsRatingForm()
    {
        const string page = """
            <form action="/film/708117-1917/prehlad/" method="post" id="form-stars-add" data-tab-link-first="/film/708117-1917/prehlad/">
            <input type="hidden" name="_token_" value="abc&amp;def"><input type="hidden" name="_value_" value=""><input type="hidden" name="_do" value="starRating-addRating-form-submit">
            </form>
            """;

        var form = CsfdAccountClient.FindRatingForm(page);

        Assert.Equal(("/film/708117-1917/prehlad/", "abc&def"), form);
        Assert.Null(CsfdAccountClient.FindRatingForm("<form id=\"frm-loginForm\"></form>"));
    }

    [Fact]
    public void UserAgent_IsAValidHeader()
    {
        using var http = new System.Net.Http.HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd(CsfdTvTipsClient.UserAgent);
    }

    [Fact]
    public void SolveChallenge_FindsHashWithLeadingZeros()
    {
        var page = """<script id="anubis_challenge" type="application/json">{"rules":{"algorithm":"fast","difficulty":2},"challenge":{"id":"abc","randomData":"deadbeef"}}</script>""";

        var solved = CsfdTvTipsClient.SolveChallenge(page);

        Assert.NotNull(solved);
        Assert.Equal("abc", solved!.Value.Id);
        Assert.StartsWith("00", solved.Value.Hash);
        var expected = System.Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("deadbeef" + solved.Value.Nonce))).ToLowerInvariant();
        Assert.Equal(expected, solved.Value.Hash);
    }

    [Fact]
    public void SolveChallenge_GivesUpOnTooHighDifficulty()
    {
        var page = """<script id="anubis_challenge" type="application/json">{"rules":{"algorithm":"fast","difficulty":6},"challenge":{"id":"abc","randomData":"deadbeef"}}</script>""";

        Assert.Null(CsfdTvTipsClient.SolveChallenge(page));
    }

    [Fact]
    public void BotUserAgent_IsHonestAndValidHeader()
    {
        using var http = new System.Net.Http.HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd(CsfdTvTipsClient.BotUserAgent);
        Assert.StartsWith("jellyfin-plugin-csfd/", CsfdTvTipsClient.BotUserAgent);
        Assert.DoesNotContain("Mozilla", CsfdTvTipsClient.BotUserAgent);
    }

    [Fact]
    public void AnubisVersion_ReadsVersionScript()
    {
        Assert.Equal("v1.28.2", CsfdTvTipsClient.AnubisVersion("""<script id="anubis_version" type="application/json">"v1.28.2"</script>"""));
        Assert.Equal("?", CsfdTvTipsClient.AnubisVersion("<html></html>"));
    }

    [Fact]
    public void SolveChallenge_RealAnubis128Format()
    {
        // Skrátená skutočná výzva z csfd.cz (Anubis v1.28.2, 2026-11-27).
        var page = """<script id="anubis_version" type="application/json">"v1.28.2"</script><script id="anubis_challenge" type="application/json">{"rules":{"algorithm":"fast","difficulty":1},"challenge":{"issuedAt":"2026-11-27T13:03:47.758343526+01:00","metadata":{"Referer":"","User-Agent":"x"},"id":"01a21ce3-e7ae-7535-bece-53c0087e531b","method":"fast","randomData":"1862d72dae41864a","policyRuleHash":"3a9fde8140e918cd","difficulty":1,"spent":false,"extensions":null}}</script>""";

        var solved = CsfdTvTipsClient.TrySolveChallenge(page, out _);

        Assert.NotNull(solved);
        Assert.Equal("01a21ce3-e7ae-7535-bece-53c0087e531b", solved!.Value.Id);
        Assert.StartsWith("0", solved.Value.Hash);
    }

    [Theory]
    [InlineData("""{"rules":{"algorithm":"fast","difficulty":1},"challenge":null}""", "challenge je Null")]
    [InlineData("""{"rules":{"algorithm":"fast","difficulty":1}}""", "challenge je chýba")]
    [InlineData("""{"rules":{"algorithm":"preact","difficulty":1},"challenge":{"id":"a","randomData":"b"}}""", "preact")]
    [InlineData("""{"rules":{"algorithm":"metarefresh","difficulty":1},"challenge":{"id":"a","randomData":"b"}}""", "metarefresh bez")]
    [InlineData("""{"rules":null,"challenge":{"id":"a","randomData":"b"}}""", "rules")]
    [InlineData("""{"rules":{"algorithm":"fast","difficulty":1},"challenge":{"id":"a"}}""", "randomData")]
    [InlineData("""nie-json""", "JSON")]
    public void TrySolveChallenge_UnexpectedFormat_GivesReasonInsteadOfThrowing(string json, string expectedReason)
    {
        var page = $"""<script id="anubis_challenge" type="application/json">{json}</script>""";

        var solved = CsfdTvTipsClient.TrySolveChallenge(page, out var reason);

        Assert.Null(solved);
        Assert.Contains(expectedReason, reason);
    }

    [Fact]
    public void TryParseMetaRefresh_ReadsAnubisMetarefreshChallenge()
    {
        var page = """<script id="anubis_challenge" type="application/json">{"rules":{"algorithm":"metarefresh","difficulty":1},"challenge":{"id":"x","randomData":"y"}}</script>"""
            + """<meta http-equiv="refresh" content="2; url=/.within.website/x/cmd/anubis/api/pass-challenge?challenge=abc&amp;id=x&amp;redir=%2Ffilm%2F1%2F">""";

        Assert.True(CsfdTvTipsClient.TryParseMetaRefresh(page, new System.Uri("https://www.csfd.cz/film/1/zajimavosti/"), out var delay, out var url));
        Assert.True(delay >= System.TimeSpan.FromSeconds(2));
        Assert.Equal("https://www.csfd.cz/.within.website/x/cmd/anubis/api/pass-challenge?challenge=abc&id=x&redir=%2Ffilm%2F1%2F", url.AbsoluteUri);
    }

    [Fact]
    public void TryParseMetaRefresh_PrefersRefreshHeader()
    {
        // Anubis v1.28 náhodne dáva URL len do hlavičky Refresh – stránka potom meta tag nemá.
        var page = """<script id="anubis_challenge" type="application/json">{"rules":{"algorithm":"metarefresh","difficulty":1}}</script>""";

        Assert.True(CsfdTvTipsClient.TryParseMetaRefresh(
            page,
            new System.Uri("https://www.csfd.sk/film/8365/zaujimavosti/"),
            out _,
            out var url,
            "2; url=/.within.website/x/cmd/anubis/api/pass-challenge?challenge=abc&id=x&redir=%2Ffilm%2F8365%2Fzaujimavosti%2F"));
        Assert.Equal("www.csfd.sk", url.Host);
        Assert.Contains("challenge=abc&id=x", url.Query);
        Assert.False(CsfdTvTipsClient.TryParseMetaRefresh(page, new System.Uri("https://www.csfd.sk/film/8365/zaujimavosti/"), out _, out _));
    }

    [Theory]
    [InlineData("""<meta http-equiv="refresh" content="2; url=https://evil.example/.within.website/x/cmd/anubis/api/pass-challenge?a=1">""")]
    [InlineData("""<meta http-equiv="refresh" content="2; url=/inde/">""")]
    [InlineData("""<p>bez meta</p>""")]
    public void TryParseMetaRefresh_RejectsForeignOrMissingTarget(string meta)
    {
        var page = """<script id="anubis_challenge" type="application/json">{}</script>""" + meta;

        Assert.False(CsfdTvTipsClient.TryParseMetaRefresh(page, new System.Uri("https://www.csfd.cz/film/1/zajimavosti/"), out _, out _));
    }

    [Fact]
    public void SolveChallenge_StopsOnCancellation()
    {
        var page = """<script id="anubis_challenge" type="application/json">{"rules":{"algorithm":"fast","difficulty":5},"challenge":{"id":"abc","randomData":"deadbeef"}}</script>""";
        using var cts = new System.Threading.CancellationTokenSource();
        cts.Cancel();

        Assert.Throws<System.OperationCanceledException>(() => CsfdTvTipsClient.SolveChallenge(page, null, cts.Token));
    }

    [Theory]
    [InlineData("https://cas.csfd.cz/login?x=1&amp;y=2", "https://cas.csfd.cz/login?x=1&y=2")]
    [InlineData("/prihlasenie/?do=login", "https://www.csfd.sk/prihlasenie/?do=login")]
    [InlineData("http://cas.csfd.cz/login", null)]
    [InlineData("https://evil.example/csfd.cz", null)]
    [InlineData("https://csfd.cz.evil.example/", null)]
    public void Account_ResolvesOnlyCsfdHttpsLoginAction(string action, string? expected)
        => Assert.Equal(expected, CsfdAccountClient.ResolveLoginAction(action, new System.Uri("https://www.csfd.sk/prihlasenie/"))?.ToString());

    [Fact]
    public void Account_DetectsLoggedInPage()
    {
        Assert.True(CsfdAccountClient.IsLoggedInPage("""<a href="/odhlasit/?do=x">Odhlásiť</a>""", "cloudmaker"));
        Assert.True(CsfdAccountClient.IsLoggedInPage("""<a href="/uzivatel/867446-cloudmaker/prehlad/">""", "CloudMaker"));
        Assert.False(CsfdAccountClient.IsLoggedInPage("""<p>Recenzia od cloudmaker, odhlásiť sa</p><a href="/prihlasenie/">""", "cloudmaker"));
        Assert.False(CsfdAccountClient.IsLoggedInPage("""<a href="/uzivatel/1-cloudmakerx/prehlad/">""", "cloudmaker"));
    }
}
