#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The marketplace comparison of one variant (data model section 7, row <c>MarketplaceComparison</c>).</summary>
public sealed record MarketplaceComparisonReadModel(
    int VariantIdentifier,
    IReadOnlyList<MarketplaceComparisonRowReadModel> Rows);
