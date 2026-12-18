namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// The price level of one variant over time, as a multiplier of its current prices. It is a random walk generated
/// backwards from the anchor hour (multiplier 1) with a step of at most <see cref="PricesSampleSettings.MaximumDailyStep"/>
/// per day; between the midnights it is interpolated linearly. Every series of the variant moves with it.
/// </summary>
internal sealed class SamplePriceWalk
{
    private readonly List<(DateTime Time, decimal Multiplier)> points;

    private SamplePriceWalk(List<(DateTime Time, decimal Multiplier)> points)
    {
        this.points = points;
    }

    /// <summary>The number of random numbers <see cref="Generate"/> draws.</summary>
    public static int DrawCount => PricesSampleSettings.HistoryDays + 1;

    /// <summary>A walk that never moves (used where no draw is wanted).</summary>
    public static SamplePriceWalk Flat { get; } = new([(DateTime.MinValue, 1m)]);

    /// <summary>Draws exactly <see cref="DrawCount"/> numbers from <paramref name="random"/>, most recent step first.</summary>
    public static SamplePriceWalk Generate(SampleTimeline timeline, Random random)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        ArgumentNullException.ThrowIfNull(random);

        var generated = new List<(DateTime Time, decimal Multiplier)> { (timeline.NowHour, 1m) };
        var level = 1m;
        var previousTime = timeline.NowHour;

        // The first midnight at or before the anchor hour is today's; the steps then go back one day at a time.
        for (var daysAgo = 0; daysAgo <= PricesSampleSettings.HistoryDays; daysAgo++)
        {
            var midnight = SampleTimeline.Midnight(timeline.DaysAgo(daysAgo));
            var draw = (decimal)((random.NextDouble() * 2d) - 1d);
            var elapsedDays = (decimal)(previousTime - midnight).TotalHours / 24m;
            level /= 1m + (draw * PricesSampleSettings.MaximumDailyStep * Math.Min(1m, elapsedDays));
            if (midnight < previousTime)
            {
                generated.Add((midnight, level));
                previousTime = midnight;
            }
        }

        generated.Reverse();
        return new SamplePriceWalk(generated);
    }

    /// <summary>The multiplier at a moment; before the first point it is the first multiplier, after the last it is 1.</summary>
    public decimal MultiplierAt(DateTime time)
    {
        if (time <= points[0].Time)
        {
            return points[0].Multiplier;
        }

        for (var index = 1; index < points.Count; index++)
        {
            if (time <= points[index].Time)
            {
                var (earlierTime, earlier) = points[index - 1];
                var (laterTime, later) = points[index];
                var fraction = (decimal)(time - earlierTime).Ticks / (laterTime - earlierTime).Ticks;
                return earlier + ((later - earlier) * fraction);
            }
        }

        return points[^1].Multiplier;
    }
}
