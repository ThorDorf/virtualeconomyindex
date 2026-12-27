#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Which prices count for a gap. The rules keep wrong prices out: a gap that is too good is an error, not a bargain.</summary>
/// <param name="MinimumPrice">The lowest price of an item that is compared.</param>
/// <param name="MinimumQuantity">The pieces a marketplace must have for sale, when it says how many it has.</param>
/// <param name="MinimumTotalQuantity">The pieces that must be for sale on all marketplaces together.</param>
/// <param name="MinimumGapPercent">The smallest gap that is shown, in percent of the lower price.</param>
/// <param name="MaximumGapPercent">The largest gap that is believed, in percent of the lower price.</param>
/// <param name="MaximumReferenceDistancePercent">How far a price may lie from the reference price of the item, in percent of the smaller of the two.</param>
/// <param name="MaximumSaleAboveReferencePercent">How far above the reference price a trade may sell, in percent.</param>
/// <param name="MaximumAgeMinutes">How long ago each of the two prices may have been confirmed.</param>
/// <param name="Count">The largest number of items in each list.</param>
public sealed record PriceGapRules(
    decimal MinimumPrice,
    int MinimumQuantity,
    int MinimumTotalQuantity,
    decimal MinimumGapPercent,
    decimal MaximumGapPercent,
    decimal MaximumReferenceDistancePercent,
    decimal MaximumSaleAboveReferencePercent,
    int MaximumAgeMinutes,
    int Count);
