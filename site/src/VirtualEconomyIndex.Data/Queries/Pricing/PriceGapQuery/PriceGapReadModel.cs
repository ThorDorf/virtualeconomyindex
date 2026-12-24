#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One item that costs less on one marketplace than on another.</summary>
/// <param name="VariantIdentifier">The variant whose prices are compared.</param>
/// <param name="ItemName">The name of the item.</param>
/// <param name="ItemSlug">The slug of the item.</param>
/// <param name="VariantLabel">The label of the variant.</param>
/// <param name="VariantSlug">The slug of the variant.</param>
/// <param name="ImageSourceUrl">The picture of the item.</param>
/// <param name="PagePath">The page of the variant, or of its item.</param>
/// <param name="LowMarketplace">Where it costs least.</param>
/// <param name="LowPrice">The lowest price there, with the fee of the buyer when that is known.</param>
/// <param name="HighMarketplace">Where it costs more.</param>
/// <param name="HighPrice">The lowest price there; in a trade what the seller keeps of it.</param>
/// <param name="ObservedAtUtc">When the older of the two prices was last confirmed.</param>
public sealed record PriceGapReadModel(
    int VariantIdentifier,
    string ItemName,
    string ItemSlug,
    string VariantLabel,
    string VariantSlug,
    string? ImageSourceUrl,
    string PagePath,
    PriceGapMarketplaceReadModel LowMarketplace,
    decimal LowPrice,
    PriceGapMarketplaceReadModel HighMarketplace,
    decimal HighPrice,
    DateTime ObservedAtUtc)
{
    public decimal Gap => HighPrice - LowPrice;

    public decimal GapPercent => Gap / LowPrice * 100m;
}
