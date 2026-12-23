namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The <c>SurpriseItems</c> configuration section: which items are worth opening by chance.</summary>
public sealed class SurpriseItemQueryOptions
{
    public const string SectionName = "SurpriseItems";

    /// <summary>"Surprise me" picks among this many items of a game, those with the highest value for sale.</summary>
    public int PoolSize { get; set; } = 200;

    /// <summary>With fewer items that have a line than this, a new game picks among its best items without one.</summary>
    public int MinimumItemsWithLine { get; set; } = 20;

    /// <summary>An item needs this many daily closes, or its page has no line to look at.</summary>
    public int MinimumHistoryDays { get; set; } = 7;

    /// <summary>The highest close must be at least this many percent above the lowest, or the line is flat.</summary>
    public decimal MinimumMovePercent { get; set; } = 3m;

    /// <summary>The kinds of item to pick from, by game slug, such as the skins of Counter-Strike 2 and not its stickers. A game that is not listed picks from all.</summary>
    public Dictionary<string, string[]> ClassKeys { get; } = new(StringComparer.Ordinal);

    public bool IsValid() => PoolSize > 0 && MinimumItemsWithLine >= 0 && MinimumHistoryDays > 0 && MinimumMovePercent >= 0m;
}
