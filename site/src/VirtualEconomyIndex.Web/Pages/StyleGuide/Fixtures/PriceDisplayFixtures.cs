namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the PriceDisplay style guide entry (convention C5 of the DES task file). The clock is fixed at 16 Dec 2026, 14:05 UTC.</summary>
public static class PriceDisplayFixtures
{
    /// <summary>The design document's example price.</summary>
    public const decimal Amount = 31.20m;

    /// <summary>A rise of 4.1 percent.</summary>
    public const decimal Gain = 4.1m;

    /// <summary>A fall of 2.4 percent.</summary>
    public const decimal Loss = -2.4m;

    /// <summary>A change that rounds to 0.0 percent.</summary>
    public const decimal Neutral = 0.02m;

    /// <summary>A seven-digit price.</summary>
    public const decimal SevenDigitAmount = 1284500m;

    /// <summary>A price below one cent.</summary>
    public const decimal SubCentAmount = 0.004312m;

    /// <summary>The window of the 7-day change case.</summary>
    public const string SevenDays = "7 days";

    /// <summary>The source named in the title.</summary>
    public const string Source = "Skinport";

    /// <summary>Four minutes before the fixed clock.</summary>
    public static readonly DateTimeOffset FreshObservedAt = new(2026, 12, 16, 14, 1, 0, TimeSpan.Zero);

    /// <summary>Nine hours before the fixed clock: stale.</summary>
    public static readonly DateTimeOffset StaleObservedAt = new(2026, 12, 16, 5, 5, 0, TimeSpan.Zero);
}
