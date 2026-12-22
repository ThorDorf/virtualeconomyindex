namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The training methods of a list side by side.</summary>
/// <param name="Bars">The cheapest item of each method that is traded enough, the cheapest method first.</param>
/// <param name="Tables">One table for the methods that use the items of the list, and one for each method with items of its own.</param>
/// <param name="Example">The question of the page answered with one item, or null when a price is missing.</param>
/// <param name="Explanations">What each method needs.</param>
public sealed record ItemPriceListMethodComparison(
    IReadOnlyList<ItemPriceListMethodBar> Bars,
    IReadOnlyList<ItemPriceListMethodTable> Tables,
    string? Example,
    IReadOnlyList<ItemPriceListMethodExplanation> Explanations);
