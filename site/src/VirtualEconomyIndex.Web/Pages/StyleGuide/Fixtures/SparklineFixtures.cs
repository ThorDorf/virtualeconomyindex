namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample series for the sparkline style guide entry (convention C5 of the DES task file).</summary>
public static class SparklineFixtures
{
    /// <summary>Seven closes that end higher than they start: a gain of about 2.9 percent.</summary>
    public static IReadOnlyList<decimal> Gain { get; } = [31.20m, 30.80m, 31.10m, 30.95m, 31.40m, 31.75m, 32.10m];

    /// <summary>Seven closes that end lower than they start: a loss of about 5.1 percent.</summary>
    public static IReadOnlyList<decimal> Loss { get; } = [32.10m, 31.75m, 31.90m, 31.40m, 31.20m, 30.80m, 30.45m];

    /// <summary>Seven closes that move but end where they started: neutral.</summary>
    public static IReadOnlyList<decimal> Neutral { get; } = [31.20m, 31.90m, 30.70m, 31.40m, 31.05m, 31.00m, 31.20m];

    /// <summary>Seven identical closes: drawn at mid-height, neutral.</summary>
    public static IReadOnlyList<decimal> Flat { get; } = [31.20m, 31.20m, 31.20m, 31.20m, 31.20m, 31.20m, 31.20m];

    /// <summary>No closes at all: the empty dash.</summary>
    public static IReadOnlyList<decimal> Empty { get; } = [];

    /// <summary>Thirty deterministic closes, a rise with small swings.</summary>
    public static IReadOnlyList<decimal> ThirtyPoints { get; } =
        Enumerable.Range(0, 30).Select(index => 100m + index * 7 % 11 + index / 4m).ToArray();

    /// <summary>The width of the custom-size case, in units.</summary>
    public const int CustomWidth = 60;

    /// <summary>The height of the custom-size case, in units.</summary>
    public const int CustomHeight = 16;

    /// <summary>The percentage printed beside the gain series in the beside-percentage case.</summary>
    public const decimal BesideChangePercent = 2.9m;
}
