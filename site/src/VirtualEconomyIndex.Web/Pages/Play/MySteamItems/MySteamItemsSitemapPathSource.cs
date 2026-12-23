using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>Adds the page to the static sitemap once it is listed.</summary>
public sealed class MySteamItemsSitemapPathSource(IOptions<MySteamItemsOptions> options) : StaticSitemapPathSource
{
    private static readonly DateTime LastModifiedAtUtc = new(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);

    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<SitemapUrl>>(options.Value.IsListed ? [new SitemapUrl(MySteamItemsPaths.Page, LastModifiedAtUtc)] : []);
}
