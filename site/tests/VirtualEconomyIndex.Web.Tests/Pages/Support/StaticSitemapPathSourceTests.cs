using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

public sealed class StaticSitemapPathSourceTests
{
    [Fact]
    public async Task The_urls_are_the_paths_the_subclass_supplies()
    {
        IStaticSitemapPathSource source = new TwoPathSource();

        var urls = new List<SitemapUrl>();
        await foreach (var url in source.GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(url);
        }

        Assert.Equal(TwoPathSource.Paths, urls);
    }

    private sealed class TwoPathSource : StaticSitemapPathSource
    {
        public static readonly SitemapUrl[] Paths =
        [
            new("/", new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            new("/about/", new DateTime(2026, 12, 16, 9, 30, 0, DateTimeKind.Utc)),
        ];

        protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<SitemapUrl>>(Paths);
    }
}
