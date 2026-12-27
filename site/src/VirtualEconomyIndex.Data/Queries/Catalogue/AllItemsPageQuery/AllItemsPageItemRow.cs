using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The state of a served item page with its item and the price of its default variant.</summary>
internal sealed class AllItemsPageItemRow
{
    public required PageIndexState State { get; init; }

    public required Item Item { get; init; }

    public decimal? Price { get; init; }

    public decimal? ChangePercent7Days { get; init; }
}
