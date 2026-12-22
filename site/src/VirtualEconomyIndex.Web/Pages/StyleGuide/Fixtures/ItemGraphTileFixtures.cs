using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemTint;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the ItemGraphTile examples.</summary>
public static class ItemGraphTileFixtures
{
    public static ItemGraphTileContent Gain { get; } =
        new("AK-47 | Redline", "#", ItemImageFixtures.ImageKey, 2, 32.10m, 2.9m, SparklineFixtures.Gain);

    public static ItemGraphTileContent Loss { get; } =
        new("M4A4 | Howl", "#", ItemImageFixtures.ImageKey, 0, 4420m, -5.1m, SparklineFixtures.Loss);

    public static ItemGraphTileContent MissingPicture { get; } = Gain with { ImageKey = null, TintHue = null };

    public static ItemGraphTileContent MissingGraph { get; } = Gain with { ChangePercent = null, DailyCloses = [] };

    public static ItemGraphTileContent MissingPrice { get; } = Gain with { Price = null, ChangePercent = null, DailyCloses = null };

    /// <summary>Something that is not priced in dollars, such as an index.</summary>
    public static ItemGraphTileContent ValueText { get; } = MissingPicture with { Name = "CS2 100", Price = null, ValueText = "1,044.50" };

    public static ItemGraphTileContent LongName { get; } =
        Gain with { Name = "Sticker | Ninjas in Pyjamas (Holo) | Katowice 2014", Price = 12450m };

    /// <summary>One tile per hue, then the neutral one.</summary>
    public static IReadOnlyList<ItemGraphTileContent> EveryHue { get; } =
        Enumerable.Range(0, ItemTintColour.HueCount)
            .Select(hue => Gain with { Name = "Hue " + hue.ToString(System.Globalization.CultureInfo.InvariantCulture), TintHue = hue })
            .Append(Gain with { Name = "No hue", TintHue = null })
            .ToList();
}
