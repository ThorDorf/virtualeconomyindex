namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>
/// Sample data for the RelativeTime examples. The style guide clock is fixed at 16 Dec 2026, 14:05 UTC, so each value
/// is an offset from that instant.
/// </summary>
public static class RelativeTimeFixtures
{
    /// <summary>Thirty seconds before the fixed clock: "just now".</summary>
    public static readonly DateTimeOffset JustNow = new(2026, 12, 16, 14, 4, 30, TimeSpan.Zero);

    /// <summary>Four minutes before the fixed clock: "4 minutes ago" (the value of the design document example).</summary>
    public static readonly DateTimeOffset FourMinutesAgo = new(2026, 12, 16, 14, 1, 0, TimeSpan.Zero);

    /// <summary>Three hours before the fixed clock: "3 hours ago".</summary>
    public static readonly DateTimeOffset ThreeHoursAgo = new(2026, 12, 16, 11, 5, 0, TimeSpan.Zero);

    /// <summary>Two days before the fixed clock: "2 days ago".</summary>
    public static readonly DateTimeOffset TwoDaysAgo = new(2026, 12, 14, 14, 5, 0, TimeSpan.Zero);

    /// <summary>Eight days before the fixed clock: the date, "9 Dec 2026".</summary>
    public static readonly DateTimeOffset EightDaysAgo = new(2026, 12, 8, 14, 5, 0, TimeSpan.Zero);

    /// <summary>The prefix of the prefixed case.</summary>
    public const string Prefix = "Updated";
}
