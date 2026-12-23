using System.Globalization;

namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

/// <summary>
/// The daily closes of an item as a line, with the price of the alert as a level across it. Positions are percent of the height
/// from the top, so the drawing fits any size.
/// </summary>
public sealed class AlertGraph
{
    /// <summary>The coordinate system of <see cref="Line"/>; it is stretched to the size of the graph.</summary>
    public const int Width = 300;
    public const int Height = 100;

    /// <summary>The range always reaches this far around the price now, so that every suggested price is on the graph.</summary>
    private const decimal ReachAroundPrice = 0.25m;

    /// <summary>A price outside the range is drawn at the edge.</summary>
    private const decimal Edge = 3m;

    private AlertGraph(string line, decimal low, decimal high, decimal? target)
    {
        (Line, Low, High) = (line, low, high);
        TargetPosition = target is { } price ? Math.Clamp(Position(price), Edge, 100m - Edge) : null;
    }

    /// <summary>The points of the line for an SVG polyline.</summary>
    public string Line { get; }

    /// <summary>The same points closed along the bottom, for the ground below the line.</summary>
    public string Ground => string.Create(CultureInfo.InvariantCulture, $"{Line} {Width},{Height} 0,{Height}");

    /// <summary>The price at the bottom.</summary>
    public decimal Low { get; }

    /// <summary>The price at the top.</summary>
    public decimal High { get; }

    /// <summary>Where the price of the alert is; null for an alert on a change.</summary>
    public decimal? TargetPosition { get; }

    /// <summary>Builds the graph, or null when there are fewer than two prices.</summary>
    /// <param name="closes">The daily closes, oldest first.</param>
    /// <param name="price">The price now, the end of the line.</param>
    /// <param name="target">The price of the alert, or null.</param>
    public static AlertGraph? Build(IReadOnlyList<decimal> closes, decimal? price, decimal? target)
    {
        ArgumentNullException.ThrowIfNull(closes);
        var values = price is { } now ? [.. closes, now] : closes;
        if (values.Count < 2)
        {
            return null;
        }

        var low = Math.Min(values.Min(), values[^1] * (1m - ReachAroundPrice));
        var high = Math.Max(values.Max(), values[^1] * (1m + ReachAroundPrice));
        var points = values.Select((value, index) => string.Create(
            CultureInfo.InvariantCulture,
            $"{(decimal)index * Width / (values.Count - 1):0.##},{(high - value) / (high - low) * Height:0.##}"));
        return new AlertGraph(string.Join(' ', points), low, high, target);
    }

    private decimal Position(decimal price) => decimal.Round((High - price) / (High - Low) * 100m, 2);
}
