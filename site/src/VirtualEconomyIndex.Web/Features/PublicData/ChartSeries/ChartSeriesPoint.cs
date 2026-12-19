namespace VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

/// <summary>One point of a chart series: the day and the value.</summary>
public sealed record ChartSeriesPoint(DateOnly Time, decimal Value);

/// <summary>One named line of the chart; <paramref name="Slot"/> selects its colour (design system section 6.3).</summary>
public sealed record ChartSeriesLine(string Name, int Slot, IReadOnlyList<ChartSeriesPoint> Points);
