namespace VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;

/// <summary>One offer with everything the view prints around it.</summary>
/// <param name="Offer">The offer.</param>
/// <param name="IsLowest">True for the one offer with the lowest total buyer price.</param>
/// <param name="IsStale">True when the observation is at the stale level.</param>
/// <param name="Rel">The <c>rel</c> value of the outbound link.</param>
/// <param name="ActionText">"View on {Name}".</param>
/// <param name="DifferenceText">What the item costs more here than at the lowest known price, or null.</param>
/// <param name="AfterFeesText">"After fees $x · " for a phone, where that column is hidden, or null.</param>
/// <param name="SummaryText">The line under the name before the time: "n listings · ".</param>
public sealed record MarketplaceComparisonRowModel(
    MarketplaceOffer Offer,
    bool IsLowest,
    bool IsStale,
    string Rel,
    string ActionText,
    string? DifferenceText,
    string? AfterFeesText,
    string SummaryText);
