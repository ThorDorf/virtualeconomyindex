namespace VirtualEconomyIndex.Web.Components.VariantSelector;

/// <summary>One cell of a variant table, resolved by <see cref="VariantSelectorViewComponent"/>.</summary>
/// <param name="Url">The link target; <c>null</c> for a cell that is printed without a link.</param>
/// <param name="PriceText">The formatted price; <c>null</c> when a link has no price (the missing value is printed) and for an unavailable cell (a dash).</param>
/// <param name="IsCurrent">Whether the cell is the current variant (<c>aria-current="page"</c>).</param>
public sealed record VariantSelectorCellModel(string? Url, string? PriceText, bool IsCurrent)
{
    /// <summary>Whether the cell links to a variant page.</summary>
    public bool IsLink => Url is not null;
}
