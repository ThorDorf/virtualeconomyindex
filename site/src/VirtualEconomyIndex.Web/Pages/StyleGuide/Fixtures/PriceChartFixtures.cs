using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the PriceChart style guide entry (convention C5 of the DES task file). The clock is fixed at 16 Dec 2026, 14:05 UTC; every series ends on 16 Dec 2026.</summary>
public static class PriceChartFixtures
{
    /// <summary>The heading of every case.</summary>
    public const string Title = "Price history";

    /// <summary>The last day of every series.</summary>
    public static readonly DateOnly LastDate = new(2026, 12, 16);

    /// <summary>The ranges that are part of Plus in the locked case.</summary>
    public static IReadOnlyList<ChartRange> LockedRanges { get; } = [ChartRange.OneYear, ChartRange.All];

    /// <summary>The JSON address of the upgrade, shown on the figure of the ninety days case.</summary>
    public const string SeriesUrl = "/api/internal/chart/ak-47-redline-field-tested/?range=90-days";

    /// <summary>Ninety daily closes of a skin: 29.94 to 31.20, low 28.90, high 33.10.</summary>
    public static IReadOnlyList<ChartPoint> NinetyDays { get; } = Daily(
        90,
        index => 31m + Math.Round((decimal)Math.Sin(index / 6.0) * 1.6m, 2) + (index % 7 - 3) * 0.05m,
        (0, 29.94m),
        (31, 28.90m),
        (62, 33.10m),
        (89, 31.20m));

    /// <summary>The summary sentence of <see cref="NinetyDays"/>.</summary>
    public const string NinetyDaysSummary = "AK-47 | Redline (Field-Tested): $31.20, up 4.2% over 90 days, range $28.90 to $33.10. Source: Skinport.";

    /// <summary>Seven daily closes.</summary>
    public static IReadOnlyList<ChartPoint> SevenDays { get; } = Daily(7, index => 30.80m + index * 0.07m, (6, 31.20m));

    /// <summary>The summary sentence of <see cref="SevenDays"/>.</summary>
    public const string SevenDaysSummary = "AK-47 | Redline (Field-Tested): $31.20, up 1.3% over 7 days, range $30.80 to $31.22. Source: Skinport.";

    /// <summary>Ninety daily closes of an index: 1,000.00 to 1,084.20.</summary>
    public static IReadOnlyList<ChartPoint> IndexPoints { get; } = Daily(
        90,
        index => 1000m + index * 0.9m + Math.Round((decimal)Math.Sin(index / 5.0) * 12m, 2),
        (0, 1000m),
        (89, 1084.20m));

    /// <summary>The summary sentence of <see cref="IndexPoints"/>.</summary>
    public const string IndexPointsSummary = "VEI CS2 100: 1,084.20 points, up 8.4% over 90 days, range 988.50 to 1,096.80 points. Source: Virtual Economy Index.";

    /// <summary>Ninety daily values of a share, in percent: 10.0 to 12.4.</summary>
    public static IReadOnlyList<ChartPoint> Percent { get; } = Daily(
        90,
        index => 11m + Math.Round((decimal)Math.Sin(index / 9.0) * 0.8m, 2),
        (0, 10.0m),
        (89, 12.4m));

    /// <summary>The summary sentence of <see cref="Percent"/>.</summary>
    public const string PercentSummary = "Share of the CS2 market held by rifles: 12.4%, up 24.0% over 90 days, range 10.0% to 12.4%. Source: Virtual Economy Index.";

    /// <summary>One close only: the empty state.</summary>
    public static IReadOnlyList<ChartPoint> Empty { get; } = Daily(1, _ => 31.20m);

    /// <summary>The summary of the empty case, which is not printed.</summary>
    public const string EmptySummary = "";

    /// <summary>One thousand daily closes, which the server reduces to 400 points.</summary>
    public static IReadOnlyList<ChartPoint> FourHundredPoints { get; } = Daily(
        1000,
        index => 24m + index * 0.007m + Math.Round((decimal)Math.Sin(index / 23.0) * 2.5m, 2),
        (999, 31.20m));

    /// <summary>The summary sentence of <see cref="FourHundredPoints"/>.</summary>
    public const string FourHundredPointsSummary = "AK-47 | Redline (Field-Tested): $31.20, up 28.8% over the full history, range $21.60 to $33.80. Source: Skinport.";

    /// <summary>Ninety daily closes of a sticker below one dollar: a few cents.</summary>
    public static IReadOnlyList<ChartPoint> SubCentValues { get; } = Daily(
        90,
        index => 0.04m + Math.Round((decimal)Math.Sin(index / 7.0) * 0.008m, 3),
        (0, 0.031m),
        (89, 0.047m));

    /// <summary>The summary sentence of <see cref="SubCentValues"/>.</summary>
    public const string SubCentValuesSummary = "Sticker | Sample: $0.05, up 51.6% over 90 days, range $0.03 to $0.05. Source: Skinport.";

    /// <summary>The series with <paramref name="count"/> daily points ending on <see cref="LastDate"/>; <paramref name="overrides"/> set single points by index.</summary>
    private static List<ChartPoint> Daily(int count, Func<int, decimal> value, params (int Index, decimal Value)[] overrides)
    {
        var fixedValues = overrides.ToDictionary(item => item.Index, item => item.Value);
        return Enumerable.Range(0, count)
            .Select(index => new ChartPoint(
                LastDate.AddDays(index - (count - 1)),
                fixedValues.TryGetValue(index, out var fixedValue) ? fixedValue : value(index)))
            .ToList();
    }
}
