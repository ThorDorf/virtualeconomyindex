using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>An <c>Indexable</c> item page state with its item, the source of the all-items sitemap.</summary>
internal sealed class AllItemsPageIndexableItemRow
{
    public required PageIndexState State { get; init; }

    public required Item Item { get; init; }
}
