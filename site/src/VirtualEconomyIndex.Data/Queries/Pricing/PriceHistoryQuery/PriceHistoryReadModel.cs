#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The history of one variant, reference price (no marketplace) or one marketplace, oldest point first.</summary>
public sealed record PriceHistoryReadModel(
    int VariantIdentifier,
    short? MarketplaceIdentifier,
    PriceHistoryGranularity Granularity,
    IReadOnlyList<PriceHistoryPointReadModel> Points);
