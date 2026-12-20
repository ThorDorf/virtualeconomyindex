using System.Globalization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.SparklineRendering;

/// <summary>Turns a series of daily closes into sparkline polyline points (design document section 6.2). Pure; no ASP.NET Core types.</summary>
public static class SparklineRenderer
{
    private const int Padding = 2;
    private const int CoordinateBufferLength = 40;

    public static SparklineRendering Render(IReadOnlyList<decimal> points, int width = 120, int height = 32)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(width, 2 * Padding);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(height, 2 * Padding);

        int count = points.Count;
        if (count < 2)
        {
            return new SparklineRendering(string.Empty, ChangeDirection.Neutral, true, width, height);
        }

        decimal minimum = points[0];
        decimal maximum = points[0];
        for (int index = 1; index < count; index++)
        {
            decimal value = points[index];
            if (value < minimum)
            {
                minimum = value;
            }

            if (value > maximum)
            {
                maximum = value;
            }
        }

        decimal range = maximum - minimum;
        decimal drawableWidth = width - 2 * Padding;
        decimal drawableHeight = height - 2 * Padding;

        // Two passes so that exactly one string is allocated: the first measures, the second writes.
        Span<char> scratch = stackalloc char[CoordinateBufferLength];
        int totalLength = 0;
        for (int index = 0; index < count; index++)
        {
            int xLength = FormatCoordinate(ComputeX(index, count, drawableWidth), scratch);
            int yLength = FormatCoordinate(ComputeY(points[index], maximum, range, drawableHeight, height), scratch);
            totalLength += xLength + 1 + yLength + (index > 0 ? 1 : 0);
        }

        string polylinePoints = string.Create(
            totalLength,
            (points, count, maximum, range, drawableWidth, drawableHeight, height),
            static (span, state) =>
            {
                Span<char> buffer = stackalloc char[CoordinateBufferLength];
                int position = 0;
                for (int index = 0; index < state.count; index++)
                {
                    if (index > 0)
                    {
                        span[position++] = ' ';
                    }

                    int xLength = FormatCoordinate(ComputeX(index, state.count, state.drawableWidth), buffer);
                    buffer[..xLength].CopyTo(span[position..]);
                    position += xLength;
                    span[position++] = ',';
                    int yLength = FormatCoordinate(
                        ComputeY(state.points[index], state.maximum, state.range, state.drawableHeight, state.height),
                        buffer);
                    buffer[..yLength].CopyTo(span[position..]);
                    position += yLength;
                }
            });

        return new SparklineRendering(polylinePoints, DirectionOf(points[0], points[count - 1]), false, width, height);
    }

    private static decimal ComputeX(int index, int count, decimal drawableWidth)
        => Padding + index * drawableWidth / (count - 1);

    private static decimal ComputeY(decimal value, decimal maximum, decimal range, decimal drawableHeight, int height)
        => range == 0m ? height / 2m : Padding + (maximum - value) / range * drawableHeight;

    private static int FormatCoordinate(decimal coordinate, Span<char> destination)
    {
        decimal rounded = Math.Round(coordinate, 1, MidpointRounding.AwayFromZero);
        rounded.TryFormat(destination, out int written, "0.#", CultureInfo.InvariantCulture);
        return written;
    }

    private static ChangeDirection DirectionOf(decimal first, decimal last)
    {
        if (first == 0m)
        {
            return ChangeDirection.Neutral;
        }

        decimal percent = Math.Round((last - first) / first * 100m, 1, MidpointRounding.AwayFromZero);
        if (percent == 0m)
        {
            return ChangeDirection.Neutral;
        }

        // A negative first point would flip the sign; the direction is that of the move itself.
        bool rising = last > first;
        return rising ? ChangeDirection.Gain : ChangeDirection.Loss;
    }
}
