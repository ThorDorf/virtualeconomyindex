using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceGuess;

/// <summary>
/// "Will it end the day above this price?" on the page of an item whose price moves. <c>price-guess.js</c> keeps the guess where <c>daily-game.js</c> looks for it,
/// and the front page gives the answer the next day.
/// </summary>
public sealed class PriceGuessSection(TomorrowPrices prices) : IPageSection<ItemPageContext>
{
    public int Order => 250;

    public string PartialPath => "~/Pages/Items/PriceGuess/_PriceGuess.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.SelectedVariant is { ReferencePrice.Amount: var price } variant
            && await prices.GetQuestionOfAsync(PriceGuessItem.Of(context.Item, variant, price), PriceGuessPaths.Of(context.Item.Game.Slug, context.Item.Item.Slug), cancellationToken) is { } question
            ? new PriceGuessModel(question, prices.Today, prices.NextRoundAtUtc)
            : null;
    }
}
