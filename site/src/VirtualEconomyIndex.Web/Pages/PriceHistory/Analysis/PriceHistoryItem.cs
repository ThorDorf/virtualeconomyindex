namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;

/// <summary>An item with its prices in coins, one per week.</summary>
/// <param name="Name">The name as in the game.</param>
/// <param name="Slug">The slug of its item page, and of its price history.</param>
/// <param name="PictureKey">The picture key, or null.</param>
/// <param name="GroupSlug">The group it is listed in; null for the bond.</param>
/// <param name="Prices">The guide price of each week.</param>
/// <param name="DailyTrades">The average number traded on a day of the last weeks; 0 when unknown.</param>
/// <param name="Swing">The size of a normal weekly change, in percent.</param>
public sealed record PriceHistoryItem(string Name, string Slug, string? PictureKey, string? GroupSlug, PriceSeries Prices, long DailyTrades, double Swing)
{
    /// <summary>The name without the state at its end, and that state: "Scythe of Vitur" and "uncharged".</summary>
    public (string Name, string? State) SplitName()
    {
        var start = Name.EndsWith(')') ? Name.LastIndexOf(" (", StringComparison.Ordinal) : -1;
        return start > 0 && Name.Length - start > 5 ? (Name[..start], Name[(start + 2)..^1]) : (Name, null);
    }
}
