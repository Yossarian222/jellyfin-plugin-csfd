using Jellyfin.Plugin.Csfd.Api;
using Xunit;

namespace Jellyfin.Plugin.Csfd.Tests;

public class CsfdGalleryTests
{
    private const string Html = """
        <div class="gallery-item">
          <div class="updated-box updated-box-media">
            <div class="box-copyright"><div><p class="p-box-copyright">Fotka © 1994 Paramount Pictures</p></div></div>
            <figure class="figure-skeleton"><div class="media-img"><picture>
              <img src="//image.pmgstatic.com/cache/resized/w663/files/images/film/photos/000/146/146448_08a693.jpg" loading="lazy" width="663" height="435" alt="Forrest Gump - Z filmu - Tom Hanks, Sally Field" />
            </picture></div></figure>
            <figcaption>
              <a href="/tvorca/330-tom-hanks/prehlad/">Tom Hanks</a>,
              <a href="/tvorca/541-sally-field/prehlad/">Sally Field</a>
            </figcaption>
          </div>
        </div>
        <div class="article article-native"><a href="/tvorca/1-nie-toto/prehlad/">Reklama</a></div>
        <div class="gallery-item">
          <div class="updated-box updated-box-media">
            <figure class="figure-skeleton"><div class="media-img"><picture>
              <img src="//image.pmgstatic.com/cache/resized/w663/files/images/film/photos/000/147/147246_ef18b3.jpg" alt="Forrest Gump - Z nakrúcania" />
            </picture></div></figure>
          </div>
        </div>
        """;

    [Fact]
    public void ParseGallery_ReadsPhotosKindPeopleAndCopyright()
    {
        var photos = CsfdGalleryClient.ParseGallery(Html);

        Assert.Equal(2, photos.Count);
        Assert.Equal("https://image.pmgstatic.com/cache/resized/w1326/files/images/film/photos/000/146/146448_08a693.jpg", photos[0].Url);
        Assert.Equal("Z filmu", photos[0].Kind);
        Assert.Equal("Fotka © 1994 Paramount Pictures", photos[0].Copyright);
        Assert.Equal(new[] { "Tom Hanks", "Sally Field" }, photos[0].People.ConvertAll(p => p.Name));
        Assert.Equal(330, photos[0].People[0].Id);
        Assert.Equal("Z nakrúcania", photos[1].Kind);
        Assert.Empty(photos[1].People);
    }

    [Fact]
    public void ParseGallery_KindWithDashInTitleAndForeignHostSkipped()
    {
        const string html = """
            <div class="gallery-item"><figure><img src="//image.pmgstatic.com/cache/resized/w663/a.jpg" alt="Mission: Impossible - Dead Reckoning - Z filmu - Tom Cruise" /></figure>
            <figcaption><a href="/tvorca/1-tom-cruise/prehlad/">Tom Cruise</a></figcaption></div>
            <div class="gallery-item"><figure><img src="https://evil.example/b.jpg" alt="X - Z filmu" /></figure></div>
            """;

        var photos = CsfdGalleryClient.ParseGallery(html);

        var photo = Assert.Single(photos);
        Assert.Equal("Z filmu", photo.Kind);
    }

    [Fact]
    public void ParseGallery_EmptyWithoutGallery()
    {
        Assert.Empty(CsfdGalleryClient.ParseGallery("<html><body>nic</body></html>"));
    }
}
