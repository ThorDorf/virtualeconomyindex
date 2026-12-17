#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Writers;

/// <summary>
/// One raw observation of a variant on a marketplace (data model section 2.2, <c>price_observations</c>).
/// A delisting is <see cref="Price"/> null with <see cref="Quantity"/> 0.
/// </summary>
public readonly record struct PriceObservationRow(
    int VariantIdentifier,
    short MarketplaceIdentifier,
    DateTime ObservedAtUtc,
    decimal? Price,
    int? Quantity);
