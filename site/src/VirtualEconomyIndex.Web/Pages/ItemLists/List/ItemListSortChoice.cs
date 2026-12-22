using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>One sort order the page offers: the <c>sort</c> and <c>direction</c> values and the query's order.</summary>
public sealed record ItemListSortChoice(string Sort, string Direction, ItemListSort Order, string LabelKey)
{
    /// <summary>The orders in the order of the links; the first is the default of the bare URL.</summary>
    public static IReadOnlyList<ItemListSortChoice> All { get; } =
    [
        new("market-capitalisation", "descending", ItemListSort.MarketCapitalisationDescending, "SortMarketCapitalisation"),
        new("price", "ascending", ItemListSort.PriceAscending, "SortPriceAscending"),
        new("price", "descending", ItemListSort.PriceDescending, "SortPriceDescending"),
        new("change-7-days", "descending", ItemListSort.Change7DaysDescending, "SortChange7Days"),
        new("name", "ascending", ItemListSort.NameAscending, "SortName"),
    ];

    public static ItemListSortChoice Default => All[0];

    /// <summary>
    /// The choice of the two parameters, or <c>null</c> when they name none. A missing direction is the first one of the sort;
    /// a missing sort is the default sort.
    /// </summary>
    public static ItemListSortChoice? Find(string? sort, string? direction)
    {
        var name = sort ?? Default.Sort;
        return All.FirstOrDefault(choice => string.Equals(choice.Sort, name, StringComparison.Ordinal)
            && (direction is null || string.Equals(choice.Direction, direction, StringComparison.Ordinal)));
    }
}
