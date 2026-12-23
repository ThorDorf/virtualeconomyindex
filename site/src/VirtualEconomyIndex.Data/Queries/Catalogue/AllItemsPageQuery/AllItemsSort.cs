namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The orders of the page with every item of a game.</summary>
public enum AllItemsSort
{
    /// <summary>The highest reference price first; items without a price stand last.</summary>
    PriceDescending,

    /// <summary>By name; the star of knives and gloves is not part of the alphabet.</summary>
    Name,
}
