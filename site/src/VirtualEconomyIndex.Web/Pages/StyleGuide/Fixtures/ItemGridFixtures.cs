using VirtualEconomyIndex.Web.Components.ItemGrid;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the ItemGrid examples.</summary>
public static class ItemGridFixtures
{
    /// <summary>Six items.</summary>
    public static readonly IReadOnlyList<ItemGridEntry> SixItems = [.. ItemCardFixtures.Cases.Take(6).Select(found => found.Entry)];

    /// <summary>Twelve items.</summary>
    public static readonly IReadOnlyList<ItemGridEntry> TwelveItems = [.. SixItems, .. SixItems];
}
