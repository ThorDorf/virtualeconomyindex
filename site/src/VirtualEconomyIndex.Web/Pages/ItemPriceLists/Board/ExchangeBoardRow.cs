using VirtualEconomyIndex.Web.Components.SparklineRendering;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;

/// <summary>One item on the board.</summary>
/// <param name="Name">The name of the item.</param>
/// <param name="UrlPath">The item page, or null while that page is hidden.</param>
/// <param name="Price">The latest daily close.</param>
/// <param name="PreviousPrice">The close before it, from which the price turns over; null when the price is the same.</param>
/// <param name="Line">The closes of the last 30 days.</param>
/// <param name="MonthChange">The change over 30 days.</param>
/// <param name="WindowChange">The change over the long window of the game.</param>
/// <param name="DailyVolume">The units traded per day.</param>
/// <param name="DailyValue">The value traded per day.</param>
public sealed record ExchangeBoardRow(
    string Name,
    string? UrlPath,
    ExchangeBoardFigure Price,
    string? PreviousPrice,
    SparklineRendering Line,
    ExchangeBoardFigure MonthChange,
    ExchangeBoardFigure WindowChange,
    ExchangeBoardFigure DailyVolume,
    ExchangeBoardFigure DailyValue);
