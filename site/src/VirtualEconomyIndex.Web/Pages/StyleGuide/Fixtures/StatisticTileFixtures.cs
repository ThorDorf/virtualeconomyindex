namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the StatisticTile style guide entry (convention C5 of the DES task file).</summary>
public static class StatisticTileFixtures
{
    /// <summary>The label of the default and most cases.</summary>
    public const string Label = "30 day high";

    /// <summary>The formatted value of the default case.</summary>
    public const string Value = "$33.10";

    /// <summary>The longest realistic label: about 60 characters.</summary>
    public const string LongLabel = "Lowest listing price across all marketplaces, last 24 hours";

    /// <summary>A compact value; the full value goes in its title.</summary>
    public const string CompactValue = "$1.2M";

    /// <summary>The full value of <see cref="CompactValue"/>, shown as the title.</summary>
    public const string CompactFullValue = "$1,204,500";

    /// <summary>The value of a missing statistic: empty, so the tile prints the missing-value em dash.</summary>
    public const string Missing = "";

    /// <summary>The link target of the methodology link.</summary>
    public const string MethodologyUrl = "/methodology/price/";

    /// <summary>The note of the note case: the date of an all-time high.</summary>
    public const string Note = "12 Dec 2026";

    /// <summary>When the value was observed: four minutes before the fixed style guide clock.</summary>
    public static readonly DateTimeOffset ObservedAt = new(2026, 12, 16, 14, 1, 0, TimeSpan.Zero);

    /// <summary>The change of the gain case, in percent.</summary>
    public const decimal GainPercent = 4.1m;

    /// <summary>The change of the loss case, in percent.</summary>
    public const decimal LossPercent = -12.3m;

    /// <summary>Eight tiles of a statistic grid: label, formatted value and change in percent (null for none).</summary>
    public static readonly (string Label, string Value, decimal? ChangePercent)[] GridOfEight =
    [
        ("Market value", "$4.21B", 2.4m),
        ("24 hour volume", "12.4K", -0.8m),
        ("30 day high", "$33.10", null),
        ("30 day low", "$28.90", 0m),
        ("Listings", "1,204", 6.0m),
        ("Median sale", "$31.20", -4.6m),
        ("All time high", "$1,204.50", null),
        ("Items tracked", "18,450", 0.2m),
    ];
}
