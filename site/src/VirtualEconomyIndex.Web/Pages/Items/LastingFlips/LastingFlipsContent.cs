namespace VirtualEconomyIndex.Web.Pages.Items.LastingFlips;

/// <summary>The model of <c>_LastingFlips.cshtml</c>.</summary>
/// <param name="Rows">The items, the most profit on one buy limit first.</param>
/// <param name="EndText">The time at which the 24 hours end.</param>
/// <param name="MinimumProfitableHours">In how many of the hours each of them left a profit, at least.</param>
/// <param name="LinkUrl">The way to the whole list, or null on its own page.</param>
/// <param name="Tint">The colour of the game.</param>
public sealed record LastingFlipsContent(IReadOnlyList<LastingFlipsRow> Rows, string EndText, int MinimumProfitableHours, string? LinkUrl, int Tint);

/// <summary>One item.</summary>
public sealed record LastingFlipsRow(LastingFlip Flip, FlipHours Hours);
