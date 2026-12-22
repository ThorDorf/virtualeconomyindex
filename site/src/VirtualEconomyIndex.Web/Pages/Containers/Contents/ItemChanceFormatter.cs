using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.Containers.Contents;

/// <summary>
/// Prints the chance of one item of a container. A rare item among many has a chance that rounds to 0.00 percent, which would
/// say that it cannot appear; it is printed as below the smallest shown value instead.
/// </summary>
public sealed class ItemChanceFormatter(IDisplayFormatter formatter, IStringLocalizer<ItemChanceFormatter> text)
{
    private const decimal PercentFactor = 100m;
    private const decimal SmallestShownPercent = 0.01m;

    /// <summary>The chance as a percentage; <paramref name="probability"/> is a fraction from 0 to 1.</summary>
    public string Format(decimal probability)
    {
        var percent = probability * PercentFactor;
        return percent is > 0m and < SmallestShownPercent
            ? text["BelowSmallest", formatter.FormatSharePercent(SmallestShownPercent)].Value
            : formatter.FormatSharePercent(percent);
    }
}
