using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ColourWall;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.VariantSelector;
using VirtualEconomyIndex.Web.Features.Affiliates.EbaySearch;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Pages.Items.Provenance;
using VirtualEconomyIndex.Web.Pages.Items.Related;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>
/// Turns an <see cref="ItemPageContext"/> into the values the shared body prints: the headline, the variant cells and the
/// comparison offers with links from <see cref="IOutboundMarketplaceLinkBuilder"/> (convention W17). Nothing is computed
/// that the read models do not hold (convention W10).
/// </summary>
public sealed class ItemPageBodyBuilder(
    IOutboundMarketplaceLinkBuilder linkBuilder,
    EbaySearchLinkBuilder ebayLinks,
    IDisplayFormatter formatter,
    IStringLocalizer<ItemModel> text,
    IOptions<ItemPageOptions> options,
    IItemPictureColour pictureColour,
    IItemImageUrlProvider imageUrls,
    TradingCardFactory tradingCards)
{
    /// <summary>The label of the only variant of an item without versions, which tells a visitor nothing.</summary>
    private const string StandardVariantLabel = "Standard";

    /// <summary>The path of the item page.</summary>
    public static string ItemPath(string gameSlug, string itemSlug) => "/" + gameSlug + "/items/" + itemSlug + "/";

    /// <summary>The path of a variant page (decision URL-2).</summary>
    public static string VariantPath(string gameSlug, string itemSlug, string variantSlug) => ItemPath(gameSlug, itemSlug) + variantSlug + "/";

    /// <summary>
    /// The page that shows the version a list names, over the period of that list: a list that says "Well-Worn, +12% in 7 days" leads
    /// to that version and those 7 days. The page of a case has no versions. The period stands behind a "#", because robots.txt closes
    /// addresses with "?range=" and a list has to pass search engines on to the page itself; <c>linked-range.js</c> turns it into the parameter.
    /// </summary>
    /// <param name="pagePath">The page of the item, or of the case.</param>
    /// <param name="variantLabel">The label of the version.</param>
    /// <param name="variantSlug">The slug of the version.</param>
    /// <param name="windowKey">One of <see cref="MoversWindowKeys"/>, or null for a list without a period.</param>
    public static string VersionPath(string pagePath, string? variantLabel, string variantSlug, string? windowKey = null)
    {
        ArgumentNullException.ThrowIfNull(pagePath);
        var hasVersions = VariantLabels.Shown(variantLabel) is not null && pagePath.Contains("/items/", StringComparison.Ordinal);
        return (hasVersions ? pagePath + variantSlug + "/" : pagePath) + (windowKey is null ? string.Empty : "#" + ChartRangeLinks.RangeParameter + "=" + windowKey);
    }

    public ItemPageBodyModel Build(
        ItemPageContext context,
        IReadOnlyList<RenderedPageSection> sections,
        string heading,
        string imageAlternativeText)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(sections);

        var item = context.Item;
        var variant = context.SelectedVariant;
        var lowest = variant?.LowestPrice;
        var reference = variant?.ReferencePrice;
        var hasCurrentPrice = lowest is not null;

        var history = sections.Select(section => section.Model).OfType<PriceHistoryModel>().FirstOrDefault();

        // A price that players report is as old as the newest report, however lately we read it.
        DateTime? dataUpdated = context.Comparison?.Rows.Max(row => row.ReportedAtUtc) ?? new[] { reference?.ObservedAtUtc, lowest?.ObservedAtUtc }.Max();

        // Prices in a game's own currency come from the exchange inside the game: there is nothing to compare and no shop to send anyone to.
        var isOnlyOnOwnExchange = !formatter.PricesAreConvertible;
        var itemWithGame = $"{item.Game.Slug}/{item.Item.Slug}";
        OutboundMarketplaceLink? cheapestLink = null;
        if (!isOnlyOnOwnExchange && hasCurrentPrice && lowest!.MarketplaceSlug is not null && variant is not null)
        {
            cheapestLink = linkBuilder.Build(lowest.MarketplaceSlug, itemWithGame, variant.Slug, AffiliatePlacement.ItemSummary);
        }

        // An item of a game with its own exchange can go weeks without a sale; its last daily close is then the price people know.
        var lastClose = isOnlyOnOwnExchange && reference is null ? history?.Series is [.., { } last] ? last : null : null;
        var headlineAmount = reference?.Amount ?? lastClose?.Value;
        string? lastKnownText = null;
        if (lastClose is not null)
        {
            lastKnownText = text["LastKnownPrice", formatter.FormatDate(new DateTimeOffset(lastClose.Date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero))].Value;
        }
        else if (!hasCurrentPrice && reference is not null)
        {
            lastKnownText = text["LastKnownPrice", formatter.FormatDate(AsUtc(reference.ObservedAtUtc))].Value;
        }

        // Offers that say too little to make a price: the page names the cheapest, so a collector does not find an empty page.
        var askedRows = headlineAmount is null ? context.Comparison?.Rows ?? [] : [];
        var cheapestOffer = askedRows.MinBy(row => row.ListedAsk.Amount);
        var offerText = cheapestOffer is null
            ? null
            : text[askedRows is [{ Quantity: 1 }] ? "OneOffer" : "CheapestOffer", formatter.FormatPrice(cheapestOffer.ListedAsk.Amount), cheapestOffer.MarketplaceName].Value;

        var offers = new List<MarketplaceOffer>();
        foreach (var row in isOnlyOnOwnExchange ? [] : context.Comparison?.Rows ?? [])
        {
            var link = linkBuilder.Build(row.MarketplaceSlug, itemWithGame, variant?.Slug, AffiliatePlacement.ComparisonTable);
            offers.Add(new MarketplaceOffer(
                Name: row.MarketplaceName,
                // Marketplace profile pages are not built yet; the name stays plain text until they are (convention W3).
                ProfileUrl: null,
                LogoUrl: null,
                LowestAsk: row.ListedAsk.Amount,
                HighestBid: row.HighestBuyOrderPrice?.Amount,
                TotalBuyerPrice: row.TotalBuyerPrice?.Amount,
                Listings: row.Quantity,
                ObservedAt: AsUtc(row.ListedAsk.ObservedAtUtc),
                OutboundUrl: link.Url,
                IsAffiliate: link.IsAffiliate,
                IsSponsored: false));
        }

        var hasOnePriceSource = options.Value.GamesWithOnePriceSource.Contains(item.Game.Slug, StringComparer.Ordinal);
        var marketplaceCount = variant?.MarketplaceCount ?? 0;
        var card = tradingCards.Create(
            item.Game.Slug,
            item.Item.AttributesJson,
            history?.Series.Select(point => point.Value).ToList() ?? [],
            itemName: imageAlternativeText,
            imageSourceUrl: item.Item.ImageSourceUrl)?.AsMain();
        var cells = BuildVariantCells(item, variant?.Identifier);
        return new ItemPageBodyModel(
            Context: context,
            Sections: sections,
            Heading: heading,
            ImageAlternativeText: imageAlternativeText,
            Rarity: ParseRarity(item.Item.RarityName),
            HasCurrentPrice: hasCurrentPrice,
            HeadlineAmount: headlineAmount,
            LongNumberClass: StageViewComponent.LongNumberClass(headlineAmount is null ? null : formatter.FormatPrice(headlineAmount)),
            HeadlineObservedAt: reference is null ? null : AsUtc(reference.ObservedAtUtc),
            HeadlineSource: reference?.MarketplaceName,
            LastKnownPriceText: lastKnownText,
            OfferText: offerText,
            ChangePercent24Hours: hasCurrentPrice ? variant!.ChangePercent24Hours : null,
            ChangePercent7Days: hasCurrentPrice ? variant!.ChangePercent7Days : null,
            CheapestMarketplaceName: hasCurrentPrice ? lowest!.MarketplaceName : null,
            CheapestPrice: lowest?.Amount,
            SavingPercent: hasOnePriceSource ? null : Saving.Percent(reference?.Amount, lowest?.Amount, options.Value.MinimumSavingPercent),
            CheapestObservedAt: lowest is null ? null : AsUtc(lowest.ObservedAtUtc),
            IsLowConfidence: !isOnlyOnOwnExchange && hasCurrentPrice && !hasOnePriceSource && marketplaceCount >= 1 && marketplaceCount <= options.Value.LowConfidenceMaximumMarketplaces,
            DataUpdatedAtUtc: dataUpdated,
            CheapestLink: cheapestLink,
            EbayLink: ebayLinks.Build(item.Game.Slug, item.Item.Name, item.Item.AttributesJson),
            VariantCells: cells,
            CurrentVariantUrl: context.IsVariantPage && variant is not null ? VariantPath(item.Game.Slug, item.Item.Slug, variant.Slug) : null,
            ShownVariantUrl: variant is null ? null : VariantPath(item.Game.Slug, item.Item.Slug, variant.Slug),
            ShownVariantLabel: item.Variants.Count > 1 || (isOnlyOnOwnExchange && variant?.Label != StandardVariantLabel) ? variant?.Label : null,
            PriceSourceUrl: options.Value.PriceSourceUrls.GetValueOrDefault(item.Game.Slug),
            SeasonDay: SeasonDay(item.Game.Slug, dataUpdated),
            Offers: offers,
            HasMarketplaceComparison: !hasOnePriceSource,
            AfterFeesMethodologyPath: options.Value.AfterFeesMethodologyPath,
            Tint: ItemTintColour.AttributeValue(card is null ? pictureColour.GetHueStep(item.Item.ImageSourceUrl, item.Game.Slug) : card.Look.Hue),
            HistoryFormat: formatter.PageNumberFormat,
            History: history?.Series ?? [],
            Ranges: BuildRanges(context, history),
            VersionCells: cells.Count == 0 ? BuildVersionCells(context) : BuildWearCells(context, cells),
            Shelf: BuildShelf(sections, hasCard: card is not null),
            IsNameFirst: item.Breadcrumb.Any(entry => options.Value.NameFirstCategories.Contains(entry.Name)),
            Card: card,
            Colour: ItemColour.From(GameAttributeSerializer.Deserialize<ItemColourAttributes>(item.Item.AttributesJson)),
            WearRange: WearRangeModel.From(item.Item.AttributesJson, cells.FirstOrDefault(cell => cell.Shown) is { } shownCell ? (Exterior)(int)shownCell.Exterior : null))
        {
            HasPicture = imageUrls.HasPicture(item.Item.ImageSourceUrl),
            LastDay = history?.LastDay,
        };
    }

    /// <summary>The day of the season the price is from, the first day being 1; null without a season or before it.</summary>
    private int? SeasonDay(string gameSlug, DateTime? pricedAtUtc) =>
        pricedAtUtc is { } pricedAt
        && options.Value.SeasonStarts.TryGetValue(gameSlug, out var firstDay)
        && DateOnly.FromDateTime(pricedAt).DayNumber - firstDay.DayNumber + 1 is > 0 and var day
            ? day
            : null;

    /// <summary>The exteriors of the shown quality, then the other qualities in the shown exterior where that exists; empty when there is nothing to choose.</summary>
    private List<ItemVersionCell> BuildWearCells(ItemPageContext context, IReadOnlyList<VariantCell> cells)
    {
        if (cells.FirstOrDefault(cell => cell.Shown) is not { } shown || cells.Count < 2)
        {
            return [];
        }

        var exteriors = cells.Where(cell => cell.Quality == shown.Quality).OrderBy(cell => cell.Exterior).Select(cell => Cell("Exterior" + cell.Exterior, cell));
        var qualities = cells
            .Where(cell => cell.Quality != shown.Quality)
            .GroupBy(cell => cell.Quality)
            .OrderBy(quality => quality.Key)
            .Select(quality => Cell("Quality" + quality.Key, quality.FirstOrDefault(cell => cell.Exterior == shown.Exterior) ?? quality.OrderBy(cell => cell.Exterior).First()));
        return [.. exteriors, .. qualities];

        ItemVersionCell Cell(string textKey, VariantCell cell) => new(text[textKey].Value, CompactPrice(cell.Price), ChoicePath(context, cell), cell.Shown);
    }

    /// <summary>The versions of an item of a game without exteriors, such as the finishes of a card; empty when there is only one.</summary>
    private List<ItemVersionCell> BuildVersionCells(ItemPageContext context) => context.Item.Variants.Count < 2
        ? []
        : context.Item.Variants
            .Select(variant => new ItemVersionCell(
                variant.Label,
                CompactPrice(variant.ReferencePrice?.Amount),
                ChoicePath(context, variant.Slug, variant.IsPageServed),
                variant.Identifier == context.SelectedVariant?.Identifier))
            .ToList();

    private string? CompactPrice(decimal? amount) => amount is { } known ? formatter.FormatCompactPrice(known) : null;

    /// <summary>The items beside this one that can be shown as it is: as a picture, or as a card beside a card.</summary>
    private List<ItemShelfEntry> BuildShelf(IReadOnlyList<RenderedPageSection> sections, bool hasCard)
    {
        var shelf = sections.Select(section => section.Model).OfType<RelatedItemsModel>().FirstOrDefault()?.Shelf ?? [];
        return shelf.Where(entry => entry.IsCurrent || (hasCard ? entry.Card is not null : imageUrls.HasPicture(ItemDrawing.RealPicture(entry.ImageKey)))).ToList();
    }

    /// <summary>The page of a variant where it is served, else the item page showing that variant, with the chosen range kept.</summary>
    private static string ChoicePath(ItemPageContext context, VariantCell cell) => ChoicePath(context, cell.Slug ?? string.Empty, cell.Url is not null);

    private static string ChoicePath(ItemPageContext context, string variantSlug, bool isPageServed)
    {
        var item = context.Item;
        var isDefault = item.Variants.Any(variant => variant.Identifier == item.DefaultVariantIdentifier && variant.Slug == variantSlug);
        return WithParameters(
            isPageServed ? VariantPath(item.Game.Slug, item.Item.Slug, variantSlug) : ItemPath(item.Game.Slug, item.Item.Slug),
            !isPageServed && !isDefault ? variantSlug : null,
            context.Range,
            context.Compare);
    }

    private static string WithParameters(string path, string? variantSlug, ChartRange range, string? compare = null)
    {
        var parameters = new List<string>();
        if (variantSlug is not null)
        {
            parameters.Add(ItemPageContextFactory.VariantParameter + "=" + variantSlug);
        }

        if (range != ChartRangeLinks.Default)
        {
            parameters.Add(ChartRangeLinks.RangeParameter + "=" + ChartRangeLinks.Value(range));
        }

        if (compare is not null)
        {
            parameters.Add(ItemPageContextFactory.CompareParameter + "=" + Uri.EscapeDataString(compare));
        }

        return parameters.Count == 0 ? path : path + "?" + string.Join('&', parameters);
    }

    /// <summary>The address of the page as it is shown, with another range or another comparison.</summary>
    public static string SamePagePath(ItemPageContext context, ChartRange range, string? compare)
    {
        ArgumentNullException.ThrowIfNull(context);
        var path = context.IsVariantPage && context.SelectedVariant is not null
            ? VariantPath(context.Item.Game.Slug, context.Item.Item.Slug, context.SelectedVariant.Slug)
            : ItemPath(context.Item.Game.Slug, context.Item.Item.Slug);

        var chosenVariant = !context.IsVariantPage && context.SelectedVariant is { } selected && selected.Identifier != context.Item.DefaultVariantIdentifier
            ? selected.Slug
            : null;
        return WithParameters(path, chosenVariant, range, compare);
    }

    /// <summary>The open ranges as plain links to the same page; the default range is left out of the address.</summary>
    private List<ChoiceItem> BuildRanges(ItemPageContext context, PriceHistoryModel? history)
    {
        // A young history looks the same over every range, so there is nothing to choose.
        if (history is null || history.Offered.Count < 2)
        {
            return [];
        }

        var shown = ItemHistoryRanges.Shown(history.Offered, context.Range);
        return history.Offered
            .Select(offered => new ChoiceItem(
                offered.Months is { } months ? text["RangeMonths", months].Value : text["Range" + offered.Range].Value,
                SamePagePath(context, offered.Range, context.Compare),
                offered.Range == shown))
            .ToList();
    }

    /// <summary>The cells of the variant selector: one per variant whose attributes give a quality and an exterior.</summary>
    public static IReadOnlyList<VariantCell> BuildVariantCells(ItemPageReadModel item, int? shownVariantIdentifier = null)
    {
        ArgumentNullException.ThrowIfNull(item);

        var cells = new List<VariantCell>();
        var seen = new HashSet<(VariantQuality, VariantExterior)>();
        foreach (var variant in item.Variants)
        {
            CounterStrike2VariantAttributes? attributes;
            try
            {
                attributes = GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(variant.AttributesJson);
            }
            catch (System.Text.Json.JsonException)
            {
                continue;
            }

            if (attributes?.Exterior is not { } exterior)
            {
                continue;
            }

            var quality = attributes.IsSouvenir ? VariantQuality.Souvenir : attributes.IsStatTrak ? VariantQuality.StatTrak : VariantQuality.Normal;
            var cellExterior = (VariantExterior)(int)exterior;
            if (!seen.Add((quality, cellExterior)))
            {
                continue;
            }

            cells.Add(new VariantCell(
                quality,
                cellExterior,
                variant.ReferencePrice?.Amount,
                variant.IsPageServed ? VariantPath(item.Game.Slug, item.Item.Slug, variant.Slug) : null,
                Available: true,
                Shown: variant.Identifier == shownVariantIdentifier,
                Slug: variant.Slug));
        }

        return cells;
    }

    /// <summary>The rarity grade of a catalogue rarity name such as "Mil-Spec Grade" or "Covert", or null when it is none of the seven.</summary>
    public static RarityGrade? ParseRarity(string? rarityName)
    {
        if (string.IsNullOrWhiteSpace(rarityName))
        {
            return null;
        }

        var key = new string(rarityName.Where(char.IsLetter).ToArray()).ToLowerInvariant();
        if (key.EndsWith("grade", StringComparison.Ordinal))
        {
            key = key[..^"grade".Length];
        }

        foreach (var grade in Enum.GetValues<RarityGrade>())
        {
            if (string.Equals(grade.ToString().ToLowerInvariant(), key, StringComparison.Ordinal))
            {
                return grade;
            }
        }

        return null;
    }

    private static DateTimeOffset AsUtc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
