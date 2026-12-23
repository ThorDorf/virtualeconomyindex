using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.TradingCard;

namespace VirtualEconomyIndex.Web.Components.TradingCardFan;

/// <summary>Up to five cards held like a hand: the first one, the most valuable, stands in the middle and in front.</summary>
public sealed class TradingCardFanViewComponent : ViewComponent
{
    /// <summary>The number of places the stylesheet knows.</summary>
    public const int MaximumCardCount = 5;

    public IViewComponentResult Invoke(IReadOnlyList<TradingCardContent> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/TradingCardFan/Default.cshtml", cards.Take(MaximumCardCount).ToList());
    }
}
