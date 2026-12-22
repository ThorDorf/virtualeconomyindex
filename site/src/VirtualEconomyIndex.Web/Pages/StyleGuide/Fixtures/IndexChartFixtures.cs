using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the IndexChart style guide entry (convention C5 of the DES task file). The clock is fixed at 16 Dec 2026, 14:05 UTC; every series ends on that day.</summary>
public static class IndexChartFixtures
{
    public const string Title = "VEI CS2 100";

    /// <summary>The base statement, printed as supplied.</summary>
    public const string BaseStatement = "Base 1,000 on 18 September 2026.";

    public const string ConstituentsUrl = "#constituents";

    public const string MethodologyUrl = "/methodology/indexes/";

    public const string SeriesUrl = "/data/charts/indexes/vei-cs2-100.json?range=90-days";

    /// <summary>The last day of every series.</summary>
    public static readonly DateOnly LastDate = new(2026, 12, 16);

    /// <summary>The ranges that are part of Plus in the locked case.</summary>
    public static IReadOnlyList<ChartRange> LockedRanges { get; } = [ChartRange.OneYear, ChartRange.All];

    /// <summary>Ninety daily closes rising in a straight line from 1,000.00 to 1,044.50, so the summary is easy to check.</summary>
    public static IReadOnlyList<ChartPoint> NinetyDays { get; } = Enumerable.Range(0, 90)
        .Select(index => new ChartPoint(LastDate.AddDays(index - 89), 1000m + index * 0.5m))
        .ToList();

    /// <summary>The summary sentence of <see cref="NinetyDays"/>.</summary>
    public const string NinetyDaysSummary = "VEI CS2 100: 1,044.50 points, up 4.5% over 90 days, range 1,000.00 to 1,044.50 points. Source: Virtual Economy Index.";

    /// <summary>One close only: the empty state.</summary>
    public static IReadOnlyList<ChartPoint> Empty { get; } = [new ChartPoint(LastDate, 1000m)];

    /// <summary>The summary of the empty case, which is not printed.</summary>
    public const string EmptySummary = "";
}
