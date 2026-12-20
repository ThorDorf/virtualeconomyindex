namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>
/// Sample data for the FreshnessBadge examples. The style guide clock is fixed at 16 Dec 2026, 14:05 UTC, and the default
/// thresholds are 15 and 360 minutes, so each value sits in one level.
/// </summary>
public static class FreshnessBadgeFixtures
{
    /// <summary>Four minutes before the fixed clock: fresh, "4 minutes ago".</summary>
    public static readonly DateTimeOffset Fresh = new(2026, 12, 16, 14, 1, 0, TimeSpan.Zero);

    /// <summary>Twenty-five minutes before the fixed clock: ageing, "25 minutes ago".</summary>
    public static readonly DateTimeOffset Ageing = new(2026, 12, 16, 13, 40, 0, TimeSpan.Zero);

    /// <summary>Two days before the fixed clock: stale, "2 days ago".</summary>
    public static readonly DateTimeOffset Stale = new(2026, 12, 14, 14, 5, 0, TimeSpan.Zero);
}
