using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceGuess;

/// <summary>
/// The answer to a guess on the page of an item, for <c>daily-game.js</c>. The browser sends what it kept: the version, the day of the
/// price and what the visitor said. Nothing of it is stored here. Opened by hand it leads to the item.
/// </summary>
public sealed class PriceGuessAnswerModel(IItemPageQuery itemPageQuery, TomorrowPrices prices) : PageModel
{
    public IActionResult OnGet([FromRoute] string gameSlug, [FromRoute] string itemSlug) => LocalRedirect(ItemPageBodyBuilder.ItemPath(gameSlug, itemSlug));

    /// <summary>No content while there is no answer yet.</summary>
    public async Task<IActionResult> OnGetAnswerAsync(
        [FromRoute] string gameSlug,
        [FromRoute] string itemSlug,
        [FromQuery] string? round,
        [FromQuery] int item,
        [FromQuery] string? says,
        [FromQuery] decimal price,
        [FromQuery] bool first,
        CancellationToken cancellationToken)
    {
        if (HttpContext.Features.Get<IOutputCacheFeature>() is { } outputCache)
        {
            outputCache.Context.AllowCacheStorage = false;
        }

        Response.Headers.CacheControl = "no-store";
        if (!DateOnly.TryParseExact(round, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var priceDate)
            || says is not (HigherOrLowerModel.SaysMore or HigherOrLowerModel.SaysLess)
            || await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken) is not { } read
            || read.Variants.FirstOrDefault(variant => variant.Identifier == item) is not { } version)
        {
            return NotFound();
        }

        var answer = await prices.GetAnswerOfAsync(PriceGuessItem.Of(read, version, Math.Max(price, 0m)), PriceGuessPaths.Of(gameSlug, itemSlug), priceDate, says == HigherOrLowerModel.SaysMore, cancellationToken);
        if (answer is null)
        {
            return new NoContentResult();
        }

        if (first)
        {
            HttpContext.AddVisitEvent(VisitCounterKeys.ReturnedForAnswer);
        }

        return Partial("~/Pages/Play/TomorrowPrice/_TomorrowPriceAnswer.cshtml", answer);
    }
}
