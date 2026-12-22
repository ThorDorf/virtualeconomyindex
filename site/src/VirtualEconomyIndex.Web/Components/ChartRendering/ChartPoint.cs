namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// One daily close of a chart series (design document section 6.1). <paramref name="CarriedForward"/> marks a day
/// without an observation whose value is the previous close, set by <see cref="GapFiller"/>.
/// <paramref name="Imported"/> marks a day whose value comes from imported history (decision DATA-10).
/// </summary>
public sealed record ChartPoint(DateOnly Date, decimal Value, bool CarriedForward = false, bool Imported = false);
