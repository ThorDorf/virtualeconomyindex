namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>The best known item of a game with its price line.</summary>
/// <param name="Name">The name, without what stands in brackets.</param>
/// <param name="Path">The page of the item, or that of the game while the item has none.</param>
/// <param name="ImageKey">Its picture.</param>
/// <param name="PriceText">The current price.</param>
/// <param name="ChangePercent">The change over a week, or null when there is no price from a week ago.</param>
/// <param name="Line">The price of every day, oldest first, from 0 at the lowest to 100 at the highest; empty when it never moved.</param>
/// <param name="DayPrices">The price of the same days as text.</param>
public sealed record HomeStar(
    string Name,
    string Path,
    string ImageKey,
    string PriceText,
    decimal? ChangePercent,
    IReadOnlyList<int> Line,
    IReadOnlyList<string> DayPrices)
{
    /// <summary>The price as the picture of a link prints it.</summary>
    public required string CardPriceText { get; init; }
}
