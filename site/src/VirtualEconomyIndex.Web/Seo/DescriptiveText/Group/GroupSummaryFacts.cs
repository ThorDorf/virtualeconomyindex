namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

/// <summary>
/// The numbers and names the sentences of a collection or list page are built from (playbook section 3.4). A number
/// that does not exist is <see langword="null"/>; a family whose sentence needs it does not apply.
/// </summary>
/// <param name="GroupName">The display name of the collection or list.</param>
/// <param name="PricedItemCount">The number of priced items in the group.</param>
/// <param name="MedianPrice">The median price of the priced items in United States dollars.</param>
/// <param name="CheapestItemName">The item with the lowest price.</param>
/// <param name="CheapestItemPrice">The lowest price in the group.</param>
/// <param name="DearestItemName">The item with the highest price.</param>
/// <param name="DearestItemPrice">The highest price in the group.</param>
/// <param name="ThirtyDayMedianChangePercent">The signed change of the median price over 30 days; positive is a rise.</param>
public sealed record GroupSummaryFacts(
    string GroupName,
    int PricedItemCount = 0,
    decimal? MedianPrice = null,
    string? CheapestItemName = null,
    decimal? CheapestItemPrice = null,
    string? DearestItemName = null,
    decimal? DearestItemPrice = null,
    decimal? ThirtyDayMedianChangePercent = null);
