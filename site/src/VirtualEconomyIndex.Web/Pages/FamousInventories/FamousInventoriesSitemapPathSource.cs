using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary>Adds the list and the page of each person whose inventory is open.</summary>
public sealed class FamousInventoriesSitemapPathSource(FamousInventoryBoard board) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var inventories = await board.GetAsync(cancellationToken);
        return inventories.Count == 0 ? [] :
        [
            new SitemapUrl(FamousInventoriesPaths.Page, inventories.Max(inventory => inventory.ReadAtUtc)),
            .. inventories.Select(inventory => new SitemapUrl(inventory.Path, inventory.ReadAtUtc)),
        ];
    }
}
