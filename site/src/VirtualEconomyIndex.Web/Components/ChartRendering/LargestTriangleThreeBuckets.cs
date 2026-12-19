namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// Down-samples a series with the largest-triangle-three-buckets method (design document section 6.1, "Points"):
/// the first and the last point are always kept, and from every bucket in between the point that forms the largest
/// triangle with the previously kept point and the average of the next bucket. The time coordinate is the day number.
/// </summary>
public static class LargestTriangleThreeBuckets
{
    /// <summary>The fewest points a down-sampled series may have: the first, one chosen point and the last.</summary>
    public const int MinimumThreshold = 3;

    /// <summary>
    /// At most <paramref name="threshold"/> of <paramref name="points"/> in their order; a series that is already
    /// short enough is returned unchanged.
    /// </summary>
    public static IReadOnlyList<ChartPoint> Downsample(IReadOnlyList<ChartPoint> points, int threshold)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentOutOfRangeException.ThrowIfLessThan(threshold, MinimumThreshold);

        if (points.Count <= threshold)
        {
            return points;
        }

        var sampled = new List<ChartPoint>(threshold) { points[0] };
        var bucketSize = (double)(points.Count - 2) / (threshold - 2);
        var keptIndex = 0;

        for (var bucket = 0; bucket < threshold - 2; bucket++)
        {
            var averageStart = (int)Math.Floor((bucket + 1) * bucketSize) + 1;
            var averageEnd = Math.Min((int)Math.Floor((bucket + 2) * bucketSize) + 1, points.Count);
            var averageX = 0d;
            var averageY = 0d;
            for (var index = averageStart; index < averageEnd; index++)
            {
                averageX += X(points[index]);
                averageY += Y(points[index]);
            }

            var averageCount = averageEnd - averageStart;
            averageX /= averageCount;
            averageY /= averageCount;

            var rangeStart = (int)Math.Floor(bucket * bucketSize) + 1;
            var rangeEnd = (int)Math.Floor((bucket + 1) * bucketSize) + 1;
            var keptX = X(points[keptIndex]);
            var keptY = Y(points[keptIndex]);
            var largestArea = -1d;
            var chosenIndex = rangeStart;
            for (var index = rangeStart; index < rangeEnd; index++)
            {
                var area = Math.Abs(
                    ((keptX - averageX) * (Y(points[index]) - keptY))
                    - ((keptX - X(points[index])) * (averageY - keptY)));
                if (area > largestArea)
                {
                    largestArea = area;
                    chosenIndex = index;
                }
            }

            sampled.Add(points[chosenIndex]);
            keptIndex = chosenIndex;
        }

        sampled.Add(points[^1]);
        return sampled;
    }

    private static double X(ChartPoint point) => point.Date.DayNumber;

    private static double Y(ChartPoint point) => (double)point.Value;
}
