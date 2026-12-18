namespace VirtualEconomyIndex.Domain.Calculators.FloatRange;

/// <summary>The part of a float range that falls inside one exterior.</summary>
/// <param name="WearBand">The exterior.</param>
/// <param name="LowerFloat">The lowest float of the range inside this exterior.</param>
/// <param name="UpperFloat">The highest float of the range inside this exterior.</param>
/// <param name="SharePercent">This interval's width as a percentage of the whole float range, unrounded.</param>
public sealed record WearBandInterval(WearBand WearBand, decimal LowerFloat, decimal UpperFloat, decimal SharePercent);
