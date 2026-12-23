using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Components.TradingCardSetWorth;

/// <summary>
/// What the cards of a set that the site follows cost together, beside the price of a sealed booster box of the set. Prints nothing
/// for a list that is no set of drawn cards.
/// </summary>
public sealed class TradingCardSetWorthViewComponent(
    IItemListQuery query,
    TradingCardFactory tradingCards,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    PriceConfirmationRule confirmationRule,
    IOptions<TradingCardSetWorthOptions> options,
    IStringLocalizer<TradingCardSetWorthViewComponent> text) : ViewComponent
{
    private static readonly ItemListFilter NoFilter = new(null, null, null);

    public async Task<IViewComponentResult> InvokeAsync(string gameSlug, string categoryPath, string categoryName)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(categoryPath);

        var cards = await ReadAsync(gameSlug, categoryPath);
        if (cards.Count < options.Value.MinimumCardCount || cards.Any(card => tradingCards.Create(gameSlug, card.AttributesJson, []) is null))
        {
            return Content(string.Empty);
        }

        var total = TradingCardSetTotal.Of(cards, confirmationRule);
        var first = cards[0];
        var firstCard = tradingCards.Create(gameSlug, first.AttributesJson, [])!;
        var gameHue = pictureColour.GetHueStep(null, gameSlug);
        var count = cards.Count.ToString(CultureInfo.InvariantCulture);
        var sentences = new List<string>
        {
            text["Total", count, formatter.FormatPrice(total.Price)].Value,
            text["Share", $"{firstCard.Name} {firstCard.Number}".TrimEnd(), Math.Round(first.ReferencePrice!.Amount / total.Price * 100m).ToString(CultureInfo.InvariantCulture)].Value,
        };
        var tiles = new List<ItemGraphTileContent>
        {
            new(text["TotalTile", count].Value, null, TintHue: firstCard.Look.Hue ?? gameHue, Price: total.Price, ChangePercent: total.ChangePercent, DailyCloses: total.DailyTotals),
        };
        if (await FindBoosterBoxAsync(gameSlug, categoryName) is { } box)
        {
            sentences.Add(text["BoosterBox", formatter.FormatPrice(box.ReferencePrice!.Amount)].Value);
            tiles.Add(new ItemGraphTileContent(
                box.Name,
                $"/{gameSlug}/items/{box.Slug}/",
                TintHue: gameHue,
                Price: box.ReferencePrice.Amount,
                ChangePercent: box.ChangePercent30Days,
                DailyCloses: [.. box.Sparkline.Select(point => point.Value)]));
        }

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View(
            "/Components/TradingCardSetWorth/Default.cshtml",
            new TradingCardSetWorthViewModel(text["Heading", categoryName].Value, string.Join(' ', sentences), text["Period"].Value, tiles));
    }

    /// <summary>The booster box of the set. Of several, such as a half box beside the whole one, the one with the shortest name is the plain box.</summary>
    private async Task<ItemListItemReadModel?> FindBoosterBoxAsync(string gameSlug, string setName) =>
        options.Value.BoosterBoxCategories.TryGetValue(gameSlug, out var boxes)
            ? (await ReadAsync(gameSlug, boxes))
                .Where(box => SealedTradingCardProduct.TryRead(box.AttributesJson)?.SetName == setName)
                .OrderBy(box => box.Name.Length)
                .FirstOrDefault()
            : null;

    /// <summary>The items with a price, the highest first.</summary>
    private async Task<IReadOnlyList<ItemListItemReadModel>> ReadAsync(string gameSlug, string categoryPath)
    {
        var list = await query.GetAsync(
            gameSlug, categoryPath, NoFilter, ItemListSort.PriceDescending, new PagedRequest(1, options.Value.ReadCount), HttpContext.RequestAborted);
        return [.. (list?.Items ?? []).Where(item => item.ReferencePrice is { Amount: > 0m })];
    }
}

/// <summary>The data the view prints: the total of the set and, when there is one, its booster box.</summary>
public sealed record TradingCardSetWorthViewModel(string Heading, string Lead, string Period, IReadOnlyList<ItemGraphTileContent> Tiles);
