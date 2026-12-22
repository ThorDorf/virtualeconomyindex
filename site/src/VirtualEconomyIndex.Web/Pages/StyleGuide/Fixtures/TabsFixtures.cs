using VirtualEconomyIndex.Web.Components.Tabs;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample tabs for the tabs style guide examples.</summary>
public static class TabsFixtures
{
    public const string Label = "Item categories";

    public static IReadOnlyList<TabItem> ThreeItems { get; } =
    [
        new("All", "/cs2/items/", true),
        new("Rifles", "/cs2/rifles/", false),
        new("Knives", "/cs2/knives/", false),
    ];

    public static IReadOnlyList<TabItem> SevenItems { get; } =
    [
        new("All", "/cs2/items/", true),
        new("Rifles", "/cs2/rifles/", false),
        new("Pistols", "/cs2/pistols/", false),
        new("SMGs", "/cs2/smgs/", false),
        new("Heavy", "/cs2/heavy/", false),
        new("Knives", "/cs2/knives/", false),
        new("Gloves", "/cs2/gloves/", false),
    ];

    public static IReadOnlyList<TabItem> SecondCurrent { get; } =
    [
        new("All", "/cs2/items/", false),
        new("Rifles", "/cs2/rifles/", true),
        new("Knives", "/cs2/knives/", false),
    ];
}
