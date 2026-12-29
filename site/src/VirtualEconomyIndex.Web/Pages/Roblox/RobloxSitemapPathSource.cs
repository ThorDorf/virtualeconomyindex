using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>The overview, the page of Blox Fruits and every limited item somebody offers.</summary>
public sealed class RobloxSitemapPathSource(RobloxPriceStore store) : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var limited = store.Items.Where(item => item.Kind == RobloxItemKinds.Limited && item.Price is not null).ToList();
        var newest = store.Items.Max(item => item.ReadAtUtc);
        return ValueTask.FromResult<IReadOnlyList<SitemapUrl>>(
            [new SitemapUrl(RobloxModel.PagePath, newest), new SitemapUrl(BloxFruitsModel.PagePath, newest), .. limited.Select(item => new SitemapUrl(item.Path, item.ReadAtUtc))]);
    }
}
