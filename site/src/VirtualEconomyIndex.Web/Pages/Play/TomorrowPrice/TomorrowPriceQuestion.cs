using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

namespace VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;

/// <summary>An item whose next closing price the visitor guesses.</summary>
/// <param name="Item">The item with the closing price of <paramref name="PriceDate"/>.</param>
/// <param name="PriceDate">The day of the price shown.</param>
/// <param name="PagePath">The page of the game that gives the answer, in the currency of that game.</param>
/// <param name="Picture">The picture.</param>
/// <param name="Hue">The hue step of the ground.</param>
/// <param name="PriceText">The price as printed.</param>
public sealed record TomorrowPriceQuestion(HigherOrLowerItemReadModel Item, DateOnly PriceDate, string PagePath, HigherOrLowerPicture Picture, int Hue, string PriceText)
{
    /// <summary>The day the visitor saw the price: the day after <see cref="PriceDate"/> when the page showed the price of that moment.</summary>
    public DateOnly PriceSeenOn { get; init; } = PriceDate;
}
