using System.Globalization;

namespace VirtualEconomyIndex.Web.Pages.PrimeSets;

/// <summary>A line from thirteen weeks before to a year after vaulting, as the points of an SVG shape that is stretched to its box.</summary>
/// <param name="Line">The points of the line.</param>
/// <param name="Area">The same closed along the lower edge.</param>
/// <param name="Dots">The points at vaulting, three months and a year later that are on the line.</param>
public sealed record PrimeSetGraph(string Line, string Area, IReadOnlyList<string> Dots)
{
    public const int Width = 650;

    public const int Height = 200;

    private const int Margin = 16;

    private static readonly int[] DotWeeks = [PrimeSet.WeeksBefore, PrimeSet.WeeksBefore + PrimeSet.ThreeMonthsWeek, PrimeSet.WeeksBefore + PrimeSet.WeeksAfter];

    /// <summary>Where the vaulting is, from the left.</summary>
    public static int VaultedAt => Width * PrimeSet.WeeksBefore / (PrimeSet.WeeksBefore + PrimeSet.WeeksAfter);

    /// <summary>The graph of a price or a gain for every week; null with fewer than two of them. Prices start at zero, so that a move of two platinum looks as small as it is.</summary>
    public static PrimeSetGraph? Of(IReadOnlyList<decimal?> weeks, bool startsAtZero = true)
    {
        ArgumentNullException.ThrowIfNull(weeks);
        var known = weeks.Select((value, week) => (Value: value, Week: week)).Where(point => point.Value is not null).Select(point => (Value: point.Value!.Value, point.Week)).ToList();
        if (known.Count < 2)
        {
            return null;
        }

        var (low, high) = (startsAtZero ? 0m : known.Min(point => point.Value), known.Max(point => point.Value));
        string Point((decimal Value, int Week) point) => string.Create(
            CultureInfo.InvariantCulture,
            $"{(decimal)Width * point.Week / (weeks.Count - 1):0.#},{(high == low ? Height / 2m : Margin + ((high - point.Value) / (high - low) * (Height - (2 * Margin)))):0.#}");

        var line = string.Join(' ', known.Select(Point));
        var (first, last) = (Point(known[0]).Split(',')[0], Point(known[^1]).Split(',')[0]);
        return new PrimeSetGraph(line, $"{first},{Height} {line} {last},{Height}", [.. known.Where(point => DotWeeks.Contains(point.Week)).Select(Point)]);
    }
}
