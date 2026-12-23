using VirtualEconomyIndex.Web.Components.TradingCard;

namespace VirtualEconomyIndex.Web.Components.TradingCardBinder;

/// <summary>One pocket of a binder: the card with its price below it.</summary>
/// <param name="Card">The card.</param>
/// <param name="Price">Its reference price in US dollars, or null.</param>
/// <param name="ChangePercent">Its change, or null.</param>
/// <param name="IsCurrent">Whether it is the card of the page it stands on.</param>
/// <param name="Label">A word above the price, such as "1st Edition", or null.</param>
public sealed record TradingCardPocket(TradingCardContent Card, decimal? Price, decimal? ChangePercent, bool IsCurrent = false, string? Label = null);
