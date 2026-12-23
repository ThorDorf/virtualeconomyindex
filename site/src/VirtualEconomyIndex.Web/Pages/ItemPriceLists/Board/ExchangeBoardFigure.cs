namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;

/// <summary>A figure of the board.</summary>
/// <param name="Text">The figure as it is shown.</param>
/// <param name="SortValue">The figure the board is sorted by, or null when it is not known.</param>
/// <param name="Style">The style class of a rise or a fall, or null.</param>
public sealed record ExchangeBoardFigure(string Text, string? SortValue, string? Style = null);
