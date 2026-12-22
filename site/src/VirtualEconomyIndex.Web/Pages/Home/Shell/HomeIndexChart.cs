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
    string LastPointY,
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

    /// <summary>The share of the height above the highest and below the lowest hairline; home-page.css places the labels to match.</summary>
    private const decimal VerticalPadding = 0.08m;

    /// <summary>The steps between hairlines that read as round numbers, repeated for every power of ten.</summary>
    private static readonly decimal[] RoundSteps = [1m, 2m, 2.5m, 5m, 10m];

    /// <summary>
    /// Builds the chart, or returns <c>null</c> when fewer than two points exist. <paramref name="currentValue"/> replaces the
    /// end of the line, so that the last point always equals the headline value next to it.
    /// </summary>
    public static HomeIndexChart? Build(IReadOnlyList<SparklinePointReadModel> points, decimal? currentValue = null)
    {
        if (points.Count < 2)
        {
            return null;
        }

        var values = points.Select(point => point.Value).ToList();
        if (currentValue is { } current && current != values[^1])
        {
            values.Add(current);
        }

        var minimum = values.Min();
        var maximum = values.Max();
        var (axisMinimum, axisStep) = RoundAxis(minimum, maximum);

        var line = new StringBuilder();
        for (var position = 0; position < values.Count; position++)
        {
            var x = (decimal)ViewWidth * position / (values.Count - 1);
            if (line.Length > 0)
            {
                line.Append(' ');
            }

            line.Append(Coordinate(x)).Append(',').Append(Coordinate(YFor(values[position], axisMinimum, axisStep)));
        }

        var gridLines = new[] { axisMinimum + (2 * axisStep), axisMinimum + axisStep, axisMinimum }
            .Select(value => new HomeIndexChartGridLine(value, Coordinate(YFor(value, axisMinimum, axisStep))))
            .ToList();
        var linePoints = line.ToString();
        var areaPoints = "0," + ViewHeight.ToString(CultureInfo.InvariantCulture) + " " + linePoints + " " +
            ViewWidth.ToString(CultureInfo.InvariantCulture) + "," + ViewHeight.ToString(CultureInfo.InvariantCulture);
        return new HomeIndexChart(
            linePoints,
            areaPoints,
            Coordinate(YFor(values[^1], axisMinimum, axisStep)),
            points[0].Date,
            points[^1].Date,
            minimum,
            maximum,
            values[^1] >= values[0],
            gridLines);
    }

    /// <summary>The smallest round axis of two steps that holds every value.</summary>
    private static (decimal Minimum, decimal Step) RoundAxis(decimal minimum, decimal maximum)
    {
        var range = maximum - minimum;
        if (range <= 0)
        {
            return (minimum - 1, 1);
        }

        var magnitude = 1m;
        while (magnitude * 10 <= range / 2)
        {
            magnitude *= 10;
        }

        while (magnitude > range / 2)
        {
            magnitude /= 10;
        }

        for (; ; magnitude *= 10)
        {
            foreach (var roundStep in RoundSteps)
            {
                var step = roundStep * magnitude;
                var axisMinimum = Math.Floor(minimum / step) * step;
                if (axisMinimum + (2 * step) >= maximum)
                {
                    return (axisMinimum, step);
                }
            }
        }
    }

    private static decimal YFor(decimal value, decimal axisMinimum, decimal axisStep) =>
        ViewHeight * (1 - VerticalPadding - ((value - axisMinimum) / (2 * axisStep) * (1 - (2 * VerticalPadding))));

    private static string Coordinate(decimal value) => Math.Round(value, 1).ToString("0.#", CultureInfo.InvariantCulture);
}

/// <summary>
/// A hairline across the chart at <paramref name="Value"/> and its height <paramref name="Y"/> in the view box. The three lines
/// (top, middle, bottom) always sit at the vertical padding, the middle and one minus the padding, so their labels are
/// placed by the stylesheet without inline styles (the content security policy allows none).
/// </summary>
public sealed record HomeIndexChartGridLine(decimal Value, string Y);
