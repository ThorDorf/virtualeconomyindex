using System.Globalization;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>
/// The places of a price slider. Every place is the same percentage above the one before it, so that cents and thousands of dollars
/// are equally easy to reach, and every price on it is a round one.
/// </summary>
public static class ToolPriceScale
{
    /// <summary>The number of steps of the slider.</summary>
    public const int Steps = 200;

    private const decimal LowestCents = 3m;
    private const double Span = 100_000d;
    private const string PositionSuffix = "-at";
    private const string FormerPositionSuffix = "-was";

    /// <summary>The name of the slider of a price field.</summary>
    public static string PositionField(string name) => name + PositionSuffix;

    /// <summary>The name of the hidden field that says where the slider stood when the page was printed.</summary>
    public static string FormerPositionField(string name) => name + FormerPositionSuffix;

    /// <summary>The price at a place of the slider, in cents.</summary>
    public static long CentsAt(int position)
    {
        var cents = LowestCents * (decimal)Math.Pow(Span, Math.Clamp(position, 0, Steps) / (double)Steps);
        var step = cents switch { < 100m => 1m, < 1_000m => 5m, < 10_000m => 50m, < 100_000m => 500m, _ => 5_000m };
        return (long)(Math.Round(cents / step, MidpointRounding.AwayFromZero) * step);
    }

    /// <summary>The place of the slider nearest to a price in cents.</summary>
    public static int PositionOf(long cents) =>
        cents <= LowestCents ? 0 : Math.Clamp((int)Math.Round(Math.Log((double)(cents / LowestCents)) / Math.Log(Span) * Steps), 0, Steps);

    /// <summary>The text of a price in cents as a field takes it.</summary>
    public static string TextOf(long cents) => (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>The price a request asks for: that of the slider when it was moved, otherwise the entered text.</summary>
    public static string? Read(IQueryCollection query, string name)
    {
        ArgumentNullException.ThrowIfNull(query);
        return query[PositionField(name)].ToString() is { Length: > 0 } position
            && position != query[FormerPositionField(name)].ToString()
            && int.TryParse(position, NumberStyles.None, CultureInfo.InvariantCulture, out var place)
                ? TextOf(CentsAt(place))
                : query.ContainsKey(name) ? query[name].ToString().Trim() : null;
    }

    /// <summary>Whether the request comes from the form and carries the fields of the slider, which no shared address needs.</summary>
    public static bool IsFormRequest(IQueryCollection query) => query.Keys.Any(key => key.EndsWith(FormerPositionSuffix, StringComparison.Ordinal));
}
