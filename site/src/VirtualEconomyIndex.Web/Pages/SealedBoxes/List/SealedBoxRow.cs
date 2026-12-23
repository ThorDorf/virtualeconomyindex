using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;

namespace VirtualEconomyIndex.Web.Pages.SealedBoxes.List;

/// <summary>One box of the list. A figure without a value is an empty text.</summary>
/// <param name="SetName">The set.</param>
/// <param name="VersionName">What it is within the set.</param>
/// <param name="Url">The page of the product.</param>
/// <param name="ReleaseSortValue">The release day as a number that grows with the day, or null.</param>
/// <param name="ReleaseText">The month the set came out, or null.</param>
/// <param name="LinePoints">The price line on a time axis that all rows share, so a young set has a short line; null without one.</param>
/// <param name="PreviousPrice">The price of the day before when it was another one.</param>
/// <param name="Price">The price today.</param>
/// <param name="Change">The change over the line; empty when one odd sale made it.</param>
/// <param name="ShopPrice">What it cost in shops when it came out.</param>
/// <param name="Ratio">How many times the shop price it costs today.</param>
public sealed record SealedBoxRow(
    string SetName,
    string VersionName,
    string Url,
    string? ReleaseText,
    string? ReleaseSortValue,
    string? LinePoints,
    ExchangeBoardFigure Price,
    string? PreviousPrice,
    ExchangeBoardFigure Change,
    ExchangeBoardFigure ShopPrice,
    ExchangeBoardFigure Ratio);
