using System.Globalization;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>A slider over the floats a skin can have, on a bar in the colours of the exteriors; printed by <c>_ToolWearSlider.cshtml</c>.</summary>
/// <param name="Name">The query string name of the float.</param>
/// <param name="Label">What the slider sets, for screen readers.</param>
/// <param name="Minimum">The lowest float of the skin.</param>
/// <param name="Maximum">The highest float of the skin.</param>
/// <param name="Value">The float now.</param>
public sealed record ToolWearSlider(string Name, string Label, decimal Minimum, decimal Maximum, decimal Value)
{
    /// <summary>The width of the bar in the units of its drawing.</summary>
    public const int DrawingWidth = 1000;

    /// <summary>The exteriors of the bar with their place on it.</summary>
    public IEnumerable<(WearBand WearBand, string Left, string Width)> Bands => FloatRangeCalculator
        .GetIntervals(Minimum, Maximum)
        .Select(interval => (
            interval.WearBand,
            Text((interval.LowerFloat - Minimum) / (Maximum - Minimum) * DrawingWidth),
            Text(interval.SharePercent / 100m * DrawingWidth)));

    /// <summary>A float to three decimals. It is cut, not rounded: 0.0699 is Factory New and 0.07 is not.</summary>
    public static string Text(decimal value) => decimal.Round(value, 3, MidpointRounding.ToZero).ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>An end of the range as it is; a cut one would lie outside it.</summary>
    public static string End(decimal value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
