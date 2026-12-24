using System.Globalization;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>
/// The wear a skin can have, as the bar above its prices by wear (task WEB-022 step 1): the scale from 0 to 1 in its five
/// exteriors, with the part this skin reaches filled.
/// </summary>
public sealed record WearRangeModel(string MinimumText, string MaximumText, decimal MinimumPercent, decimal MaximumPercent, IReadOnlyList<WearRangePart> Parts)
{
    private const string FloatFormat = "0.00";

    /// <summary>The bar of an item with a wear range, or null.</summary>
    /// <param name="attributesJson">The attributes of the item.</param>
    /// <param name="shownExterior">The exterior whose price the page shows, or null.</param>
    public static WearRangeModel? From(string? attributesJson, Exterior? shownExterior)
    {
        var attributes = GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(attributesJson);
        if (attributes is not { MinimumFloat: { } minimum, MaximumFloat: { } maximum }
            || minimum < 0m || maximum > 1m || minimum >= maximum)
        {
            return null;
        }

        var parts = new List<WearRangePart>();
        foreach (var exterior in Enum.GetValues<Exterior>())
        {
            var (start, end) = ExteriorFloatBands.GetBand(exterior);
            var reachedStart = Math.Max(start, minimum);
            var reachedEnd = Math.Min(end, maximum);
            parts.Add(new WearRangePart(
                ExteriorFloatBands.GetLabel(exterior),
                start * 100m,
                end * 100m,
                reachedStart * 100m,
                Math.Max(reachedEnd - reachedStart, 0m) * 100m,
                exterior == shownExterior));
        }

        return new WearRangeModel(
            minimum.ToString(FloatFormat, CultureInfo.InvariantCulture),
            maximum.ToString(FloatFormat, CultureInfo.InvariantCulture),
            minimum * 100m,
            maximum * 100m,
            parts);
    }
}

/// <summary>One exterior on the scale, in percent of its length. <see cref="ReachedPercent"/> is 0 for one the skin does not exist in.</summary>
public sealed record WearRangePart(string Name, decimal StartPercent, decimal EndPercent, decimal ReachedStartPercent, decimal ReachedPercent, bool IsShown);
