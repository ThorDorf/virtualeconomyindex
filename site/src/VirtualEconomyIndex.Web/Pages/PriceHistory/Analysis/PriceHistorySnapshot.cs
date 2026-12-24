namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;

/// <summary>Everything the price history pages of a game are made of.</summary>
/// <param name="GameIdentifier">The game.</param>
/// <param name="GameName">Its name.</param>
/// <param name="UpdatedAtUtc">When the prices of now were requested.</param>
/// <param name="Bond">The item the others can be counted in.</param>
/// <param name="Items">The items of all groups, in the order of the configuration.</param>
/// <param name="Groups">The course of each group and of all items together (<see cref="PriceHistoryPaths.AllItems"/>), by slug; 100 in the first week.</param>
public sealed record PriceHistorySnapshot(
    int GameIdentifier,
    string GameName,
    DateTime UpdatedAtUtc,
    PriceHistoryItem Bond,
    IReadOnlyList<PriceHistoryItem> Items,
    IReadOnlyDictionary<string, PriceSeries> Groups)
{
    public int LastWeek => Bond.Prices.LastWeek;
}
