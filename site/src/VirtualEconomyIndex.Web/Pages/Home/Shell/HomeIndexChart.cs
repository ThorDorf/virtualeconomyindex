using System.Globalization;
using System.Text;
using VirtualEconomyIndex.Data.Queries;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>
/// The large area chart of the featured index on the home page, drawn on the server as one SVG so that it needs no script:
/// a line, the filled area under it, and the first and last dates for the axis. Coordinates are in a fixed view box that
/// the SVG stretches to the width of the page.
/// </summary>
public sealed record HomeIndexChart(
    string LinePoints,
    string AreaPoints,
    DateOnly FirstDate,
    DateOnly LastDate,
    decimal Minimum,
    decimal Maximum,
    bool IsRising,
    IReadOnlyList<HomeIndexChartGridLine> GridLines)
{
    /// <summary>The width of the view box.</summary>
    public const int ViewWidth = 1200;

    /// <summary>The height of the view box.</summary>
    public const int ViewHeight = 320;

    /// <summary>The share of the height kept free above the highest and below the lowest value; home-page.css places the value labels to match.</summary>
    private const decimal VerticalPadding = 0.08m;

    /// <summary>Builds the chart, or returns <c>null</c> when fewer than two points exist.</summary>
    public static HomeIndexChart? Build(IReadOnlyList<SparklinePointReadModel> points)
    {
        if (points.Count < 2)
        {
            return null;
        }

        var minimum = points.Min(point => point.Value);
        var maximum = points.Max(point => point.Value);
        var range = maximum - minimum;
        if (range == 0)
        {
            range = 1;
        }

        var line = new StringBuilder();
        for (var position = 0; position < points.Count; position++)
        {
            var x = (decimal)ViewWidth * position / (points.Count - 1);
            var y = YFor(points[position].Value, minimum, range);
            if (line.Length > 0)
            {
                line.Append(' ');
            }

            line.Append(Coordinate(x)).Append(',').Append(Coordinate(y));
        }

        var gridLines = new[] { maximum, minimum + ((maximum - minimum) / 2), minimum }
            .Select(value => new HomeIndexChartGridLine(value, Coordinate(YFor(value, minimum, range))))
            .ToList();
        var linePoints = line.ToString();
        var areaPoints = "0," + ViewHeight.ToString(CultureInfo.InvariantCulture) + " " + linePoints + " " +
            ViewWidth.ToString(CultureInfo.InvariantCulture) + "," + ViewHeight.ToString(CultureInfo.InvariantCulture);
        return new HomeIndexChart(
            linePoints,
            areaPoints,
            points[0].Date,
            points[^1].Date,
            minimum,
            maximum,
            points[^1].Value >= points[0].Value,
            gridLines);
    }

    private static decimal YFor(decimal value, decimal minimum, decimal range) =>
        ViewHeight * (1 - VerticalPadding - ((value - minimum) / range * (1 - (2 * VerticalPadding))));

    private static string Coordinate(decimal value) => Math.Round(value, 1).ToString("0.#", CultureInfo.InvariantCulture);
}

/// <summary>
/// A hairline across the chart at <paramref name="Value"/> and its height <paramref name="Y"/> in the view box. The three lines
/// (highest, middle, lowest) always sit at the vertical padding, the middle and one minus the padding, so their labels are
/// placed by the stylesheet without inline styles (the content security policy allows none).
/// </summary>
public sealed record HomeIndexChartGridLine(decimal Value, string Y);
