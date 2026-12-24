using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>Limits of the watchlist, bound from <c>Pages:Watchlist</c>.</summary>
public sealed class WatchlistOptions
{
    public const string SectionName = "Pages:Watchlist";

    /// <summary>The most entries of one list (decision MON-1).</summary>
    [Range(1, 1000)]
    public int MaximumEntries { get; set; } = 200;

    /// <summary>The most items of one list that the visitor owns. They do not count towards <see cref="MaximumEntries"/>; a large inventory has several hundred kinds.</summary>
    [Range(1, 5000)]
    public int MaximumOwnedItems { get; set; } = 1000;

    /// <summary>The most pieces of one item; game currencies are counted in billions.</summary>
    [Range(1, 10_000_000_000_000)]
    public long MaximumQuantity { get; set; } = 100_000_000_000;

    /// <summary>The most valuable owned items stand as large tiles, the others in rows.</summary>
    [Range(1, 200)]
    public int OwnedTileCount { get; set; } = 12;

    /// <summary>A total says how it changed, and its line begins, only where at least this share of its value has a known price.</summary>
    [Range(1, 100)]
    public int MinimumKnownPercent { get; set; } = 90;

    /// <summary>The days each line covers.</summary>
    [Range(2, 365)]
    public int HistoryDays { get; set; } = 30;

    /// <summary>The items offered to a visitor below the list.</summary>
    [Range(0, 24)]
    public int SuggestionCount { get; set; } = 6;

    /// <summary>The items of the list on the page of the account; the link above them leads to the others.</summary>
    [Range(1, 200)]
    public int AccountItemCount { get; set; } = 12;

    /// <summary>The number of starred items the front page shows to someone who comes back.</summary>
    [Range(1, 12)]
    public int FrontPageItemCount { get; set; } = 4;
}
