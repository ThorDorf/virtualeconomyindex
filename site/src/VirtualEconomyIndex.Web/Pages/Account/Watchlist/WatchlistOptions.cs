using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>Limits of the watchlist, bound from <c>Pages:Watchlist</c>.</summary>
public sealed class WatchlistOptions
{
    public const string SectionName = "Pages:Watchlist";

    /// <summary>The most entries of one list (decision MON-1).</summary>
    [Range(1, 1000)]
    public int MaximumEntries { get; set; } = 200;

    /// <summary>The days each line covers.</summary>
    [Range(2, 365)]
    public int HistoryDays { get; set; } = 30;

    /// <summary>The items offered to a visitor below the list.</summary>
    [Range(0, 24)]
    public int SuggestionCount { get; set; } = 6;

    /// <summary>The number of starred items the front page shows to someone who comes back.</summary>
    [Range(1, 12)]
    public int FrontPageItemCount { get; set; } = 4;
}
