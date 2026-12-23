using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.TradingCard;

namespace VirtualEconomyIndex.Web.Components.TradingCardFan;

/// <summary>Up to five cards held like a hand: the first one, the most valuable, stands in the middle and in front. Pictures of real cards must not cover each other: they stand side by side in a row to leaf through.</summary>
public sealed class TradingCardFanViewComponent : ViewComponent
{
    /// <summary>The number of places the stylesheet knows.</summary>
    public const int MaximumCardCount = 5;

    /// <summary>The cards of the row that are seen before it is turned.</summary>
    private const int ShownLeafCount = 2;

    public IViewComponentResult Invoke(IReadOnlyList<TradingCardContent> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return cards.Count > 0 && cards[0].Picture is not null
            ? View("/Components/TradingCardFan/Leaves.cshtml", cards.Take(MaximumCardCount).Select((card, index) => index < ShownLeafCount ? card.AsMain() : card).ToList())
            : View("/Components/TradingCardFan/Default.cshtml", cards.Take(MaximumCardCount).ToList());
    }
}
