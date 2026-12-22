using VirtualEconomyIndex.Web.Components.ChoiceControl;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the ChoiceControl examples.</summary>
public static class ChoiceControlFixtures
{
    public const string RangeLabel = "Time range";
    public const string CategoryLabel = "Category";

    public static IReadOnlyList<ChoiceItem> Ranges { get; } =
    [
        new("1W", "?range=7d"), new("1M", "?range=30d"), new("3M", "?range=90d", true), new("1Y", "?range=1y"),
    ];

    public static IReadOnlyList<ChoiceItem> NoneCurrent { get; } = [new("Rising", "?view=rising"), new("Falling", "?view=falling")];

    public static IReadOnlyList<ChoiceItem> Categories { get; } =
    [
        new("Everything", "#", true), new("Knives", "#"), new("Gloves", "#"), new("Rifles", "#"), new("Snipers", "#"),
        new("Pistols", "#"), new("Cases", "#"), new("Stickers", "#"), new("Agents", "#"),
    ];
}
