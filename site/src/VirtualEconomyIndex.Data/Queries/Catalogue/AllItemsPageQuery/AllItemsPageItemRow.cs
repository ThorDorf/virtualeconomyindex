using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The state of a served item page with its item, the source of the all-items sitemap.</summary>
internal sealed class AllItemsPageItemRow
{
    public required PageIndexState State { get; init; }

    public required Item Item { get; init; }
}
