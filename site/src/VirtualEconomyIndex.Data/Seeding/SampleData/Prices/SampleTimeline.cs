namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>The moments every series of the price part is anchored at, derived from the anchor time.</summary>
internal sealed class SampleTimeline
{
    public SampleTimeline(DateTime nowUtc)
    {
        Now = nowUtc;
        NowHour = new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerHour), DateTimeKind.Utc);
        Today = DateOnly.FromDateTime(nowUtc);
        SummaryConfirmedAtUtc = nowUtc.AddMinutes(-PricesSampleSettings.SummaryAgeMinutes);
    }

    public DateTime Now { get; }

    /// <summary>The start of the hour that contains <see cref="Now"/>; the generated current prices belong to this moment.</summary>
    public DateTime NowHour { get; }

    public DateOnly Today { get; }

    public DateTime SummaryConfirmedAtUtc { get; }

    /// <summary>00:00 Coordinated Universal Time of a day.</summary>
    public static DateTime Midnight(DateOnly date) => date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    /// <summary>The day a number of days before today.</summary>
    public DateOnly DaysAgo(int days) => Today.AddDays(-days);
}
