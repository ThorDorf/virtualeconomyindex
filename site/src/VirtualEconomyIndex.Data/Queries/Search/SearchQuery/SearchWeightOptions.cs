#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>
/// Orders equally good titles. An item gets its liquidity score (0 to 100), and to that is added: these points times the part of the
/// title that was typed, and times the number of digits of the price. A price in the currency of a game has more digits, so it counts for less.
/// </summary>
public sealed class SearchWeightOptions
{
    public int TitleShare { get; set; }

    public int DollarPrice { get; set; }

    public int GameCurrencyPrice { get; set; }
}
