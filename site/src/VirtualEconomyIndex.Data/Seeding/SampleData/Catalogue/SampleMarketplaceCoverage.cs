namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>On which sample marketplaces the price part lists the variants of an item.</summary>
internal enum SampleMarketplaceCoverage
{
    /// <summary>Four of four marketplaces, for 90 percent of the series.</summary>
    AllMarketplaces,

    /// <summary>Skinport only: the item stays out of the index (<c>NoIndex</c> pages).</summary>
    SkinportOnly,

    /// <summary>No marketplace: the item has no price (<c>Hidden</c> pages).</summary>
    None,
}
