using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>
/// The sitemap entry of the home page (convention W13). Its item, its question and its prices are new every day, so its last
/// change is the start of the current day (Coordinated Universal Time).
/// </summary>
public sealed class HomeStaticSitemapPathSource(TimeProvider timeProvider) : StaticSitemapPathSource
{
    public const string Path = "/";

    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<SitemapUrl>>([new SitemapUrl(Path, DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime.Date, DateTimeKind.Utc))]);
}
