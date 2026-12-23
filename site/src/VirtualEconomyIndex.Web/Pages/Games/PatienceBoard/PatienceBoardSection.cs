using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.PatienceBoard;

/// <summary>
/// What waiting is worth on a market with two prices: the offer a buyer takes now, and the buy order that has to wait for a
/// seller. Right below the opening of the hub; the script lets the visitor choose the item of the sentence.
/// </summary>
public sealed class PatienceBoardSection(
    IBuyOrderPricesQuery buyOrderPricesQuery,
    IOptions<PatienceBoardOptions> options,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour) : IPageSection<GameHubContext>
{
    /// <summary>In percent. Below it the row would say that waiting saves 0.0 percent.</summary>
    private const decimal SmallestShare = 0.1m;

    public int Order => 300;

    public string PartialPath => "~/Pages/Games/PatienceBoard/_PatienceBoard.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = context.Hub.Game.Slug;
        if (!options.Value.Games.TryGetValue(gameSlug, out var game))
        {
            return null;
        }

        var prices = (await buyOrderPricesQuery.GetAsync(gameSlug, game.Items, cancellationToken))
            .Select(price => (Price: price, Share: (price.LowestPrice - price.HighestBuyOrderPrice) / price.LowestPrice * 100m))
            .Where(item => item.Share >= SmallestShare)
            .OrderByDescending(item => item.Share)
            .ToList();
        if (prices.Count < options.Value.MinimumItemCount)
        {
            return null;
        }

        var items = prices
            .Select(item => new PatienceBoardItem(
                item.Price.Name,
                item.Price.PagePath,
                formatter.FormatPrice(item.Price.LowestPrice),
                formatter.FormatPrice(item.Price.HighestBuyOrderPrice),
                formatter.FormatPrice(item.Price.LowestPrice - item.Price.HighestBuyOrderPrice),
                formatter.FormatSharePercent(item.Share),
                Math.Max(1, (int)Math.Round(item.Share / prices[0].Share * 100m))))
            .ToList();
        return new PatienceBoardModel(
            items,
            items.Find(item => item.Name == game.FirstItem) ?? items[0],
            ItemTintColour.AttributeValue(pictureColour.GetHueStep(null, gameSlug)));
    }
}
