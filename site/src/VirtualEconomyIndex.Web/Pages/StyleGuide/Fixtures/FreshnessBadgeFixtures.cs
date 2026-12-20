namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>
/// Static sample data of the FreshnessBadge style guide entry (convention C5 of the DES task file). The style guide
/// clock is fixed at 16 Dec 2026, 14:05 UTC; the default thresholds are 15 minutes (ageing) and 360 minutes (stale).
/// </summary>
public static class FreshnessBadgeFixtures
{
    /// <summary>Four minutes before the fixed clock: fresh.</summary>
    public static readonly DateTimeOffset Fresh = new(2026, 12, 16, 14, 1, 0, TimeSpan.Zero);

    /// <summary>Forty minutes before the fixed clock: ageing.</summary>
    public static readonly DateTimeOffset Ageing = new(2026, 12, 16, 13, 25, 0, TimeSpan.Zero);

    /// <summary>Nine hours before the fixed clock: stale.</summary>
    public static readonly DateTimeOffset Stale = new(2026, 12, 16, 5, 5, 0, TimeSpan.Zero);
}
