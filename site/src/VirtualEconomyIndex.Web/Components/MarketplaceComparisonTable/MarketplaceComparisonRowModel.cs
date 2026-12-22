namespace VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;

/// <summary>One offer with everything the view prints around it.</summary>
/// <param name="Offer">The offer.</param>
/// <param name="IsLowest">True for the one offer with the lowest total buyer price.</param>
/// <param name="IsStale">True when the observation is at the stale level.</param>
/// <param name="Rel">The <c>rel</c> value of the outbound link.</param>
/// <param name="ActionText">"View on {Name}".</param>
/// <param name="ListingsText">The formatted listings count, or null.</param>
/// <param name="SummaryText">The mobile line before the time: "After fees $x · n listings · ".</param>
/// <param name="FeeNotConfirmedText">The words in the after-fees cell when the buyer fee is not known, or null.</param>
public sealed record MarketplaceComparisonRowModel(
    MarketplaceOffer Offer,
    bool IsLowest,
    bool IsStale,
    string Rel,
    string ActionText,
    string? ListingsText,
    string SummaryText,
    string? FeeNotConfirmedText);
