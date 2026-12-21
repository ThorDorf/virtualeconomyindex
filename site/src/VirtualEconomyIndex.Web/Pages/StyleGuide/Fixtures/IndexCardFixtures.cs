namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data for the IndexCard style guide entry (convention C5 of the DES task file).</summary>
public static class IndexCardFixtures
{
    /// <summary>A short index name.</summary>
    public const string Name = "CS2 Market Index";

    /// <summary>The address the card links to.</summary>
    public const string Url = "/indexes/cs2-market/";

    /// <summary>A name of 60 characters, the longest realistic content.</summary>
    public const string LongName = "Counter-Strike 2 Weapon Case and Sticker Capsule Price Index";

    /// <summary>The index value of the sample cards: 1,042.37 points.</summary>
    public const decimal Value = 1042.37m;

    /// <summary>A change of 4.1 percent over 24 hours: a gain.</summary>
    public const decimal GainChangePercent = 4.1m;

    /// <summary>A change of minus 3.2 percent over 24 hours: a loss.</summary>
    public const decimal LossChangePercent = -3.2m;

    /// <summary>A change that rounds to 0.0 percent: neutral.</summary>
    public const decimal NeutralChangePercent = 0.04m;

    /// <summary>The time the sample values were last updated, three minutes before the fixed style guide clock.</summary>
    public static DateTimeOffset ObservedAt { get; } = new(2026, 12, 16, 14, 2, 0, TimeSpan.Zero);

    /// <summary>Thirty rising daily closes.</summary>
    public static IReadOnlyList<decimal> RisingPoints { get; } =
        Enumerable.Range(0, 30).Select(index => 1000m + index * 1.5m + index % 4 * 2m).ToArray();

    /// <summary>Thirty falling daily closes.</summary>
    public static IReadOnlyList<decimal> FallingPoints { get; } =
        Enumerable.Range(0, 30).Select(index => 1040m - index * 1.2m + index % 3 * 1.5m).ToArray();
}
