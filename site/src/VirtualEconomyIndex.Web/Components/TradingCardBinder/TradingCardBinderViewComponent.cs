using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.TradingCardBinder;

/// <summary>Cards in the pockets of an open binder, nine to a page and two pages side by side; on a phone the pages run on in two columns.</summary>
public sealed class TradingCardBinderViewComponent : ViewComponent
{
    private const int PocketsPerPage = 9;
    private const int PocketsPerRow = 3;

    /// <param name="pockets">The cards in their order.</param>
    /// <param name="isRow">One row of a few cards, such as the neighbours in price, instead of pages.</param>
    public IViewComponentResult Invoke(IReadOnlyList<TradingCardPocket> pockets, bool isRow = false)
    {
        ArgumentNullException.ThrowIfNull(pockets);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View(
            "/Components/TradingCardBinder/Default.cshtml",
            new TradingCardBinderViewModel(isRow ? "trading-card-row" : "trading-card-binder", [.. pockets.Chunk(isRow ? Math.Max(1, pockets.Count) : PageSizeOf(pockets.Count))]));
    }

    /// <summary>When the second page would hold one row or less, both pages share the cards evenly.</summary>
    internal static int PageSizeOf(int count) => count is > PocketsPerPage and <= PocketsPerPage + PocketsPerRow ? (count + 1) / 2 : PocketsPerPage;
}

/// <summary>The data the binder view prints.</summary>
public sealed record TradingCardBinderViewModel(string CssClass, IReadOnlyList<IReadOnlyList<TradingCardPocket>> Pages);
