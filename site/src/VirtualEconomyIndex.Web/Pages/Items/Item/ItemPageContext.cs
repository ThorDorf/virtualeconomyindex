using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>
/// What every section of the item page and the variant page is built from (task WEB-020, convention W11). Section tasks
/// implement <c>IPageSection&lt;ItemPageContext&gt;</c>.
/// </summary>
/// <param name="Item">The item page read model.</param>
/// <param name="SelectedVariant">The default variant on the item page, the visited variant on a variant page; null when the item has no variant.</param>
/// <param name="IsVariantPage">True on a variant page.</param>
/// <param name="Comparison">The marketplace comparison of <paramref name="SelectedVariant"/>, or null.</param>
/// <param name="Range">The chart range of the <c>range</c> parameter.</param>
public sealed record ItemPageContext(
    ItemPageReadModel Item,
    ItemPageVariantReadModel? SelectedVariant,
    bool IsVariantPage,
    MarketplaceComparisonReadModel? Comparison,
    ChartRange Range)
{
    /// <summary>What the <c>compare</c> parameter asks to draw beside the item (task WEB-075), or null.</summary>
    public string? Compare { get; init; }
}
