using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

public sealed class HomeStaticSitemapPathSourceTests
{
    [Fact]
    public async Task The_home_page_is_listed_with_the_newest_update_of_the_listed_articles()
    {
        var articles = new[]
        {
            Summary("a", new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 10)),
            Summary("b", new DateOnly(2026, 5, 1), new DateOnly(2026, 7, 1)),
        };
        var source = CreateSource(articles);

        var urls = await ReadAsync(source);

        var url = Assert.Single(urls);
        Assert.Equal("/", url.Path);
        Assert.Equal(new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc), url.LastModifiedUtc);
        Assert.Equal(DateTimeKind.Utc, url.LastModifiedUtc.Kind);
    }

    [Fact]
    public async Task Without_articles_the_last_change_is_the_start_of_the_current_day()
    {
        var source = CreateSource([]);

        var urls = await ReadAsync(source);

        var url = Assert.Single(urls);
        Assert.Equal("/", url.Path);
        Assert.Equal(new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc), url.LastModifiedUtc);
    }

    private static HomeStaticSitemapPathSource CreateSource(ContentSummary[] articles) =>
        new(
            new FakeContentDocumentService(articles),
            Options.Create(new HomeShellOptions()),
            new FakeTimeProvider(new DateTimeOffset(2026, 12, 20, 15, 30, 0, TimeSpan.Zero)));

    private static ContentSummary Summary(string slug, DateOnly publishedOn, DateOnly updatedOn) =>
        new($"Title {slug}", "Description", $"/learn/{slug}/", null, null, publishedOn, updatedOn);

    private static async Task<List<SitemapUrl>> ReadAsync(HomeStaticSitemapPathSource source)
    {
        var urls = new List<SitemapUrl>();
        await foreach (var url in source.GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(url);
        }

        return urls;
    }
}
