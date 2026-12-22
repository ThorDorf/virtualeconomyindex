#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>The section <c>MarketplaceGaps</c>: which prices of two marketplaces a page may set against each other item by item.</summary>
public sealed class MarketplaceGapOptions
{
    public const string SectionName = "MarketplaceGaps";

    /// <summary>
    /// A price more than this many times above or below the reference price is a single odd listing. The largest gaps would
    /// all be such listings, so the items are left out.
    /// </summary>
    public decimal MaximumFactorFromReferencePrice { get; set; } = 2m;
}
