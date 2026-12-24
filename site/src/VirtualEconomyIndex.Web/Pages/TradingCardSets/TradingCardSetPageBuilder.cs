using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.ItemLists.List;

namespace VirtualEconomyIndex.Web.Pages.TradingCardSets;

/// <summary>Builds the page of a set whose every card is known, also the cheap ones without a page of their own.</summary>
public sealed class TradingCardSetPageBuilder(
    ITradingCardSetStore store,
    IItemListQuery query,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    IOptions<TradingCardSetOptions> options,
    IOptions<ItemListOptions> listOptions,
    IStringLocalizer<TradingCardSetPage> text)
{
    public const string OrderParameter = "order";
    public const string NumberOrder = "number";
    private const string NoFollow = "nofollow";

    private static readonly ItemListFilter NoFilter = new(null, null, null);

    /// <summary>The page, or null when the category is no complete set.</summary>
    public async Task<TradingCardSetPage?> BuildAsync(
        string gameSlug, string categoryPath, bool isByNumber, IReadOnlyList<BreadcrumbItem> trail, CancellationToken cancellationToken)
    {
        var sets = await store.GetAllAsync(gameSlug, cancellationToken);
        if (sets.FirstOrDefault(set => set.Path == categoryPath) is not { } set || !set.Cards.Any(card => card.Price is not null))
        {
            return null;
        }

        // A card with a page of its own shows the price of that page.
        var list = await query.GetAsync(
            gameSlug, categoryPath, NoFilter, ItemListSort.PriceDescending, new PagedRequest(1, listOptions.Value.ReadBlockSize), cancellationToken);
        var items = (list?.Items ?? [])
            .Select(item => (Item: item, Card: GameAttributeSerializer.Deserialize<PokemonCard>(item.AttributesJson)))
            .Where(entry => entry.Card is not null)
            .GroupBy(entry => entry.Card!.ProductIdentifier)
            .ToDictionary(group => group.Key, group => group.First().Item);
        var cards = set.Cards
            .Select(card => items.GetValueOrDefault(card.ProductIdentifier) is { } item
                ? (Card: card with { Price = item.ReferencePrice?.Amount ?? card.Price }, Url: (string?)ItemListPageModelBase.ItemPath(gameSlug, item.Slug))
                : (Card: card, Url: null))
            .ToList();
        var byPrice = cards.OrderByDescending(entry => entry.Card.Price ?? 0m).ToList();
        var prices = byPrice.Select(entry => entry.Card.Price).OfType<decimal>().ToList();
        var total = prices.Sum();
        var barePath = $"/{gameSlug}/{categoryPath}/";
        var top = byPrice.Take(options.Value.FirstPictureCount).ToList();
        var hue = HueOf(top[0].Card);
        var stage = new StageContent(
            text["Heading", set.Name].Value,
            Tint: hue,
            Number: formatter.FormatPrice(total),
            Note: prices.Count == cards.Count ? text["AllCardsTogether", cards.Count].Value : text["CardsWithPrice", prices.Count, cards.Count].Value,
            UpdatedAt: new DateTimeOffset(DateTime.SpecifyKind(set.Facts.PricedAtUtc, DateTimeKind.Utc)),
            Trail: trail,
            Cards: [.. top.Select(entry => new TradingCardContent(
                entry.Card.Name, null, entry.Card.Number, set.Name, [], new TradingCardLook(hue, TradingCardTone.Rich, TradingCardFrame.Tinted, TradingCardFoil.None), entry.Url)
            {
                Picture = PictureOf(entry.Card),
                PriceText = formatter.FormatPrice(entry.Card.Price),
            })]);
        return new TradingCardSetPage(
            set.Name,
            stage,
            FiguresOf(set, prices),
            [
                new ChoiceItem(text["OrderPrice"].Value, barePath, !isByNumber, NoFollow),
                new ChoiceItem(text["OrderNumber"].Value, $"{barePath}?{OrderParameter}={NumberOrder}", isByNumber, NoFollow),
            ],
            [.. (isByNumber ? cards : byPrice).Select(entry => new TradingCardSetRow(entry.Card.Name, entry.Card.Number, formatter.FormatPrice(entry.Card.Price), entry.Url, PictureOf(entry.Card)))],
            [.. sets.Where(other => other != set).Select(other => TileOf(gameSlug, other)).OfType<TradingCardSetTile>()])
        {
            GameSlug = gameSlug,
            CategoryPath = categoryPath,
            Title = text["PageTitle", set.Name, cards.Count].Value,
            Description = text["PageDescription", set.Name, cards.Count, formatter.FormatPrice(total), byPrice[0].Card.Name, formatter.FormatPrice(prices[0])].Value,
        };
    }

    /// <summary>The most valuable cards, the cheap ones, and every version of every card where a set has more than one of any.</summary>
    private List<TradingCardSetFigure> FiguresOf(TradingCardSetReadModel set, List<decimal> prices)
    {
        var figures = new List<TradingCardSetFigure>();
        var topCount = options.Value.FirstPictureCount;
        if (prices.Count > topCount)
        {
            figures.Add(new TradingCardSetFigure(text["TopCards", topCount].Value, formatter.FormatPrice(prices.Take(topCount).Sum())));
        }

        var cheap = prices.Where(price => price < options.Value.CheapCardMaximumPrice).ToList();
        if (cheap.Count > 1)
        {
            figures.Add(new TradingCardSetFigure(
                text["CheapCards", cheap.Count, options.Value.CheapCardMaximumPrice.ToString("0.##", CultureInfo.InvariantCulture)].Value, formatter.FormatPrice(cheap.Sum())));
        }

        if (set.Facts.VersionCount > set.Cards.Count)
        {
            figures.Add(new TradingCardSetFigure(text["EveryVersion", set.Facts.VersionCount].Value, formatter.FormatPrice(set.Facts.EveryVersionPrice)));
        }

        return figures;
    }

    private TradingCardSetTile? TileOf(string gameSlug, TradingCardSetReadModel set) =>
        set.Cards.Where(card => card.Price is not null).MaxBy(card => card.Price) is { } best
            ? new TradingCardSetTile(
                set.Name,
                $"/{gameSlug}/{set.Path}/",
                formatter.FormatPrice(set.Cards.Sum(card => card.Price ?? 0m)),
                text["CardCount", set.Cards.Count].Value,
                HueOf(best),
                PictureOf(best))
            : null;

    private int? HueOf(TradingCardSetCard card) => pictureColour.GetHueStep(AddressOf(card, options.Value.PictureWidths.MaxBy(size => size.Value).Key));

    private TradingCardPicture PictureOf(TradingCardSetCard card)
    {
        var sizes = options.Value.PictureWidths.OrderBy(size => size.Value).ToList();
        return new TradingCardPicture(
            AddressOf(card, sizes[sizes.Count / 2].Key),
            string.Join(", ", sizes.Select(size => string.Create(CultureInfo.InvariantCulture, $"{AddressOf(card, size.Key)} {size.Value}w"))));
    }

    private string AddressOf(TradingCardSetCard card, string sizeName) =>
        string.Format(CultureInfo.InvariantCulture, options.Value.PictureAddress, card.ProductIdentifier, sizeName);
}
