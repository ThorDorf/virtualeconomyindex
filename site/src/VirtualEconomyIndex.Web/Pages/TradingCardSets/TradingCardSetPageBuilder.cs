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
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.ItemLists.List;
using VirtualEconomyIndex.Web.Seo.Metadata;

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
    private const string CardsEnding = " Cards";
    private const string NoFollow = "nofollow";

    private static readonly ItemListFilter NoFilter = new(null, null, null);

    /// <summary>The page, or null when the cards of the category are not stored.</summary>
    public async Task<TradingCardSetPage?> BuildAsync(
        string gameSlug, string categoryPath, bool isByNumber, IReadOnlyList<BreadcrumbItem> trail, CancellationToken cancellationToken)
    {
        if (await store.GetAsync(gameSlug, categoryPath, cancellationToken) is not { } set || !set.Cards.Any(card => card.Price is not null))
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
        var hue = HueOf(top[0].Card.ProductIdentifier);
        var isComplete = TradingCardSetNumbers.AreComplete(set.Cards) || options.Value.CompleteSetsWithOldNumbers.Contains(set.Name, StringComparer.Ordinal);
        var hasAllPrices = isComplete && prices.Count == cards.Count;

        // "Prize Pack Series card list" instead of "Prize Pack Series Cards card list".
        var listName = set.Name.EndsWith(CardsEnding, StringComparison.Ordinal) ? set.Name[..^CardsEnding.Length] : set.Name;
        var stage = new StageContent(
            text["Heading", listName].Value,
            Tint: hue,
            Number: formatter.FormatPrice(total),
            Note: prices.Count == cards.Count ? text[isComplete ? "AllCardsTogether" : "CardsTogether", cards.Count].Value : text["CardsWithPrice", prices.Count, cards.Count].Value,
            UpdatedAt: new DateTimeOffset(DateTime.SpecifyKind(set.Facts.PricedAtUtc, DateTimeKind.Utc)),
            Trail: trail,
            Cards: [.. top.Where(entry => PictureOf(entry.Card.ProductIdentifier) is not null).Select(entry => new TradingCardContent(
                entry.Card.Name, null, entry.Card.Number, set.Name, [], new TradingCardLook(hue, TradingCardTone.Rich, TradingCardFrame.Tinted, TradingCardFoil.None), entry.Url)
            {
                Picture = PictureOf(entry.Card.ProductIdentifier),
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
            [.. (isByNumber ? cards : byPrice).Select(entry => new TradingCardSetRow(entry.Card.Name, entry.Card.Number, formatter.FormatPrice(entry.Card.Price), entry.Url, PictureOf(entry.Card.ProductIdentifier)))],
            [.. Beside(await store.GetSummariesAsync(gameSlug, cancellationToken), categoryPath).Select(other => TileOf(gameSlug, other))])
        {
            GameSlug = gameSlug,
            CategoryPath = categoryPath,
            ListHeading = text[isComplete ? "AllCards" : "CardCount", cards.Count].Value,
            Title = text[hasAllPrices ? "PageTitle" : "PageTitleOfCollection", listName, prices.Count].Value,
            ShareCard = new PageShareCard(
                hasAllPrices ? text["ShareCardTitle", listName, cards.Count, formatter.FormatCardPrice(total)].Value : text["Heading", listName].Value,
                byPrice
                    .Where(entry => PictureOf(entry.Card.ProductIdentifier) is not null)
                    .Take(PageShareCard.DefaultTileCount * 2)
                    .Select(entry => formatter.Priced(AddressOf(entry.Card.ProductIdentifier, options.Value.PictureWidths.MaxBy(size => size.Value).Key), entry.Card.Price))),
            Description = text[hasAllPrices ? "PageDescription" : "PageDescriptionOfCollection", set.Name, prices.Count, formatter.FormatPrice(total), byPrice[0].Card.Name, formatter.FormatPrice(prices[0])].Value,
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

    /// <summary>The sets that came out just before and after this one, the newest first.</summary>
    private IEnumerable<TradingCardSetSummary> Beside(IReadOnlyList<TradingCardSetSummary> sets, string categoryPath)
    {
        var position = sets.ToList().FindIndex(set => set.Path == categoryPath);
        var others = sets.Where(set => set.Path != categoryPath).ToList();
        var count = options.Value.OtherSetCount;
        return others.Skip(Math.Clamp(position - (count / 2), 0, Math.Max(0, others.Count - count))).Take(count);
    }

    private TradingCardSetTile TileOf(string gameSlug, TradingCardSetSummary set) => new(
        set.Name,
        $"/{gameSlug}/{set.Path}/",
        formatter.FormatPrice(set.TotalPrice),
        text["CardCount", set.CardCount].Value,
        HueOf(set.TopProductIdentifier),
        PictureOf(set.TopProductIdentifier));

    private int? HueOf(int productIdentifier) => pictureColour.GetHueStep(AddressOf(productIdentifier, options.Value.PictureWidths.MaxBy(size => size.Value).Key));

    /// <summary>The picture, or null when the source has none.</summary>
    private TradingCardPicture? PictureOf(int productIdentifier)
    {
        if (options.Value.ProductsWithoutPicture.Contains(productIdentifier))
        {
            return null;
        }

        var sizes = options.Value.PictureWidths.OrderBy(size => size.Value).ToList();
        return new TradingCardPicture(
            AddressOf(productIdentifier, sizes[sizes.Count / 2].Key),
            string.Join(", ", sizes.Select(size => string.Create(CultureInfo.InvariantCulture, $"{AddressOf(productIdentifier, size.Key)} {size.Value}w"))));
    }

    private string AddressOf(int productIdentifier, string sizeName) =>
        string.Format(CultureInfo.InvariantCulture, options.Value.PictureAddress, productIdentifier, sizeName);
}
