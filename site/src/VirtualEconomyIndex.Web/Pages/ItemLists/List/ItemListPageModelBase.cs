using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Components.TradingCardFan;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>
/// The list of a category or of one weapon (task WEB-019; product specification section 3.3): filters, orders and pages are
/// GET requests rendered on the server.
/// </summary>
public abstract class ItemListPageModelBase(ItemListPageServices services) : PublicPageModel
{
    private const string NoFollow = "nofollow";

    private static readonly Dictionary<string, OtherRankReadModel> EmptyRanks = [];

    public ItemListBodyModel Body { get; private set; } = null!;

    protected async Task<IActionResult> HandleAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken)
    {
        var options = services.Options.Value;
        var text = services.Text;
        var request = ItemListRequest.Parse(Request.Query, categoryPath, services.Filters);
        if (request is null)
        {
            return NotFound();
        }

        var offset = (long)(request.PageNumber - 1) * options.PageSize;
        if (offset > int.MaxValue - options.ReadBlockSize)
        {
            return NotFound();
        }

        // A filter that finds nothing ends here, so an invented one never reaches the list query or its cache.
        var family = await services.FilterBars.ReadFamilyAsync(gameSlug, categoryPath, cancellationToken);
        if (request.IsFiltered && !ItemListFilterBarBuilder.RowsOf(family, categoryPath).Any(row => row.Matches(request.Filter)))
        {
            return NotFound();
        }

        var block = new PagedRequest((int)(offset / options.ReadBlockSize) + 1, options.ReadBlockSize);
        var list = await services.Query.GetAsync(gameSlug, categoryPath, request.Filter, request.Sort.Order, block, cancellationToken);
        if (list?.Category is null
            || PaginationWindow.Create(request.PageNumber, list.TotalCount, options.PageSize) is not { } window
            || (request.IsFiltered && list.TotalCount == 0))
        {
            return NotFound();
        }

        var barePath = "/" + list.Game.Slug + "/" + list.Category.Path + "/";
        var indexState = await services.IndexStates.ResolveAsync(barePath, cancellationToken);
        if (indexState == IndexState.Hidden)
        {
            return NotFound();
        }

        // The price of a chosen wear leads to that wear, not to the one the item page opens with.
        string PathOf(ItemListItemReadModel item) =>
            ItemPath(list.Game.Slug, item.Slug) + (request.Filter.VariantSlug is { } variant ? "?variant=" + variant : string.Empty);

        var rows = list.Items.Skip((int)(offset % options.ReadBlockSize)).Take(options.PageSize).ToList();

        // The price figures are told only when the read above holds every item of the list.
        var facts = list.TotalCount <= options.ReadBlockSize && block.PageNumber == 1
            ? ItemListFacts.From(list.Category.Name, list.Items)
            : null;
        var lowest = facts?.CheapestItemPrice is { } cheapest ? services.Formatter.FormatPrice(cheapest) : null;
        var highest = facts?.DearestItemPrice is { } dearest ? services.Formatter.FormatPrice(dearest) : null;
        var count = services.Formatter.FormatCount(list.TotalCount, CountContext.Table);

        var names = ItemListNames.For(text, list.Category.Path, list.Category.Name);
        var wording = GameText.WordingOf(list.Game.ShortName, list.Items.Count == 0 ? null : list.Items[0].AttributesJson);
        var league = services.Leagues.Of(list.Game.Slug);
        var kind = SingularOf(list.Category.Name);
        var otherRanks = services.ItemPageOptions.Value.GamesWithRanks.Contains(list.Game.Slug, StringComparer.Ordinal)
            ? await services.OtherRanks.GetAsync(list.Game.Identifier, list.Category.Path, cancellationToken)
            : EmptyRanks;
        if (otherRanks.Count > 0)
        {
            wording += GameText.RanksSuffix;
        }

        var secondCurrency = await services.ComparedCurrencies.ReadAsync(list.Game.Slug, cancellationToken);
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["wording"] = wording,
            ["weapon"] = list.Category.Name,
            ["listName"] = names.ListName,
            ["unitName"] = names.UnitName,
            ["listPhrase"] = names.ListPhrase,
            ["sentenceStart"] = names.SentenceStart,
            ["count"] = list.TotalCount.ToString(CultureInfo.InvariantCulture),
            ["gameTag"] = list.Game.ShortName,
            ["league"] = league,
            ["kind"] = kind,
            ["kindLowerCase"] = kind.ToLowerInvariant(),
        };
        var isUnrankedSecond = otherRanks.Values.FirstOrDefault()?.Label == WarframeVariant.GetLabel(0);

        // The second price of an item: at its other rank, without the unit so that it fits one line on a phone, or in the second currency of the game.
        string? SecondPriceOf(ItemListItemReadModel row) => otherRanks.TryGetValue(row.Slug, out var rank)
            ? text["PriceAtRank", rank.Label, rank.Price.ToString("#,0.##", CultureInfo.InvariantCulture)].Value
            : WorthText(secondCurrency, row);

        var isInGameCurrency = !services.Formatter.PricesAreConvertible;

        // "AK-47 skins" is right for a weapon. A whole category holds stickers, keys or rifles, which "skins" does not fit.
        var isWholeCategory = !list.Category.Path.Contains('/', StringComparison.Ordinal);
        var pattern = isInGameCurrency || isWholeCategory ? PagePatternType.ItemListInGameCurrency : PagePatternType.ItemList;
        var textSuffix = isInGameCurrency ? ItemListText.InGameCurrencySuffix : string.Empty;
        var heading = services.Patterns.BuildHeading(pattern, values);
        var introduction = BuildIntroduction(ItemListFilterBarBuilder.RowsOf(family, categoryPath), wording, list.Category.Name, names.ListPhrase, league, textSuffix);
        if (otherRanks.Count > 0)
        {
            introduction += " " + text[isUnrankedSecond ? "IntroductionHighestRankFirst" : "IntroductionUnrankedFirst"].Value;
        }

        if (secondCurrency is not null)
        {
            introduction += " " + text["IntroductionSecondCurrency", secondCurrency.Name, services.Formatter.FormatPrice(secondCurrency.Price)].Value;
        }

        DateTime? dataUpdated = list.Items.Max(item => item.ReferencePrice?.ObservedAtUtc);

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(list.Game.Slug, list.Game.Identifier);
        Metadata.CacheTags.Add(CacheTags.Catalogue(list.Game.Identifier));
        Metadata.Title = services.Patterns.BuildTitle(pattern, values, request.PageNumber);
        if (!request.IsFiltered && lowest is not null && highest is not null)
        {
            values["low"] = lowest;
            values["high"] = highest;
            Metadata.Description = services.Patterns.BuildDescription(pattern, values);
        }
        else if (!request.IsFiltered && facts is null)
        {
            Metadata.Description = text.ForGame("DescriptionWithoutRange" + textSuffix, wording, count, names.ListPhrase, list.Category.Name, list.Game.ShortName);
        }

        Metadata.CanonicalPath = services.CanonicalPaths.Build(barePath, Request.Query);
        Metadata.IndexState = indexState;
        Metadata.ContentModifiedAtUtc = dataUpdated;
        Metadata.Breadcrumb = BuildBreadcrumb(list);
        var firstPosition = ((request.PageNumber - 1) * options.PageSize) + 1;
        var entries = rows.Select(row => new ItemListEntry(row.Name, ItemPath(list.Game.Slug, row.Slug))).ToList();
        foreach (var node in services.StructuredData.Build(Metadata, heading, list.TotalCount, entries, firstPosition))
        {
            Metadata.StructuredData.Add(node);
        }

        var parentListPath = (list.Breadcrumb.Count > 1 ? list.Breadcrumb[^2].Path : null) ?? "/" + list.Game.Slug + "/";

        // Items without pictures stand on their own 30 day line instead, so the change is that of the same days.
        // A few drawings among them do not make a page of pictures.
        var hasPictures = rows.Count(row => !string.IsNullOrWhiteSpace(row.ImageSourceUrl)) * 2 > rows.Count;
        var pockets = rows
            .Select(row => (Row: row, Card: CardOf(list.Game.Slug, row, PathOf(row))))
            .Where(entry => entry.Card is not null)
            .Select(entry => new TradingCardPocket(entry.Card!, entry.Row.ReferencePrice?.Amount, entry.Row.ChangePercent30Days, Label: entry.Card!.PictureName))
            .ToList();
        var isWeekShown = request.Sort.Order == ItemListSort.Change7DaysDescending;
        Body = new ItemListBodyModel(
            request,
            barePath,
            heading,
            BuildStage(list, heading, introduction, dataUpdated, showMove: !request.IsFiltered && request.PageNumber == 1, isWholeList: facts is not null),
            ItemListSortChoice.All
                .Select(choice => new ChoiceItem(text[choice.LabelKey].Value, request.BuildUrl(barePath, choice), choice == request.Sort, NoFollow))
                .ToList(),
            [
                new ChoiceItem(text[hasPictures ? "ViewPictures" : pockets.Count == rows.Count ? "ViewCards" : "ViewLines"].Value, (request with { ShowAllColumns = false }).BuildUrl(barePath, request.Sort), !request.ShowAllColumns, NoFollow),
                new ChoiceItem(text["ViewTable"].Value, (request with { ShowAllColumns = true }).BuildUrl(barePath, request.Sort), request.ShowAllColumns, NoFollow),
            ],
            rows,
            rows.Select(row => new ItemGridEntry(
                row.Name,
                PathOf(row),
                row.ImageSourceUrl,
                row.ReferencePrice?.Amount,
                isWeekShown ? row.ChangePercent7Days : row.ChangePercent24Hours,
                text[isWeekShown ? "CardWindow7Days" : "CardWindow24Hours"].Value,
                ItemPageBodyBuilder.ParseRarity(row.RarityName),
                Note: SecondPriceOf(row),
                Tint: services.PictureColour.GetHueStep(row.ImageSourceUrl, list.Game.Slug))).ToList(),
            hasPictures || pockets.Count == rows.Count ? [] : rows.Select(row => ItemGraphTileOf(list.Game.Slug, list.Category?.Name, row, PathOf(row)) with { Note = SecondPriceOf(row) }).ToList(),

            // A list holds cards or sealed products; only a list of nothing but cards is a binder.
            pockets.Count == rows.Count ? pockets : [],
            text[!hasPictures ? "CardPeriod30Days" : isWeekShown ? "CardPeriod7Days" : "CardPeriod24Hours"].Value,
            BuildColumns(list.Game.Slug, isInGameCurrency, secondCurrency is not null ? text["ColumnSecondPrice", secondCurrency.Plural].Value : otherRanks.Count > 0 ? text[isUnrankedSecond ? "ColumnUnranked" : "ColumnHighestRank"].Value : null),
            new PaginationModel(window.CurrentPage, window.TotalPages, request.BuildUrl(barePath, request.Sort), options.PageSize),
            list.Game.Name,
            await services.Neighbours.BuildAsync(list.Game.Slug, list.Category.Path, cancellationToken),
            parentListPath,
            request.IsFiltered || request.PageNumber > 1 ? null : await services.ColourWalls.ReadForCategoryAsync(list.Game.Slug, list.Category.Path, cancellationToken))
        {
            GameSlug = list.Game.Slug,
            ItemPathOf = PathOf,
            SecondPriceOf = row => otherRanks.TryGetValue(row.Slug, out var rank) ? services.Formatter.FormatPrice(rank.Price) : WorthText(secondCurrency, row),
            CategoryPath = list.Category.Path,
            FilterBar = await services.FilterBars.BuildAsync(request, list.Game.Slug, list.Category.Path, family, list.TotalCount, cancellationToken),
            SetName = request.IsFiltered || request.PageNumber > 1 ? null : list.Category.Name,
        };

        Metadata.OpenGraph.Card = new PageShareCard(heading, rows.Select(row => services.Formatter.Priced(row.ImageSourceUrl, row.ReferencePrice?.Amount)));
        return Page();
    }

    /// <summary>The path of an item page (decision URL-2).</summary>
    public static string ItemPath(string gameSlug, string itemSlug) => "/" + gameSlug + "/items/" + itemSlug + "/";

    /// <summary>A name that ends with the name of the page, as a card's does with its set, stands on the tile without it.</summary>
    internal static string TileNameOf(string itemName, string? categoryName) =>
        categoryName is { Length: > 0 } && itemName.EndsWith(" " + categoryName, StringComparison.Ordinal)
            ? itemName[..^(categoryName.Length + 1)]
            : itemName;

    /// <summary>The price in the second currency of the game: "2,073 Divine Orbs", or "356 for 1 Divine Orb" for an item cheaper than that.</summary>
    private string? WorthText(ComparedCurrency? currency, ItemListItemReadModel item) =>
        currency?.WorthOf(item.Name, item.ReferencePrice?.Amount) is { } worth
            ? services.Text[worth.IsPiecesForOne ? "PiecesForOne" : "WorthInCurrency", worth.Amount, worth.Currency].Value
            : null;

    /// <summary>The drawn card of an item, or null when it is none.</summary>
    private TradingCardContent? CardOf(string gameSlug, ItemListItemReadModel item, string? url) =>
        services.TradingCards.Create(gameSlug, item.AttributesJson, item.Sparkline.Select(point => point.Value).ToList(), url, item.Name, item.ImageSourceUrl);

    private ItemGraphTileContent ItemGraphTileOf(string gameSlug, string? categoryName, ItemListItemReadModel item, string url) => new(
        TileNameOf(item.Name, categoryName),
        url,
        item.ImageSourceUrl,
        services.PictureColour.GetHueStep(item.ImageSourceUrl, gameSlug),
        Price: item.ReferencePrice?.Amount,
        ChangePercent: item.ChangePercent30Days,
        DailyCloses: item.Sparkline.Select(point => point.Value).ToList());

    /// <summary>The sentence under the heading tells the whole list; how many items a filter leaves stands above them.</summary>
    /// <summary>
    /// "Omen" for "Omens", as in "omen prices". Only the texts of games whose groups all form their plural with an s use it.
    /// </summary>
    private static string SingularOf(string categoryName) =>
        string.Join(' ', categoryName.Split(' ').Select(word => word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) ? word[..^1] : word));

    private string BuildIntroduction(IReadOnlyList<ItemListRowReadModel> items, string wording, string categoryName, string listPhrase, string league, string textSuffix)
    {
        var count = services.Formatter.FormatCount(items.Count, CountContext.Table);
        return items.Min(item => item.Price) is { } lowest && items.Max(item => item.Price) is { } highest
            ? services.Text.ForGame(
                "IntroductionWithRange" + textSuffix,
                wording,
                count,
                categoryName,
                services.Formatter.FormatPrice(lowest),
                services.Formatter.FormatPrice(highest),
                listPhrase,
                league)
            : services.Text.ForGame("Introduction" + textSuffix, wording, count, categoryName, string.Empty, string.Empty, listPhrase);
    }

    /// <summary>The opening of the page: the heading beside the item that moved most in 24 hours, on its own line.</summary>
    private StageContent BuildStage(ItemListReadModel list, string heading, string introduction, DateTime? dataUpdated, bool showMove, bool isWholeList)
    {
        var stage = new StageContent(
            heading,
            Lead: introduction,
            Tint: services.PictureColour.GetHueStep(null, list.Game.Slug),
            UpdatedAt: dataUpdated is { } updated ? new DateTimeOffset(DateTime.SpecifyKind(updated, DateTimeKind.Utc)) : null,
            Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());
        if (showMove && BuildCardStage(stage, list) is { } cardStage)
        {
            return cardStage;
        }

        var movers = showMove
            ? list.Items
                .Where(item => item is { ReferencePrice: not null, ChangePercent24Hours: not null and not 0m })
                .OrderByDescending(item => Math.Abs(item.ChangePercent24Hours!.Value))
                .ToList()
            : [];
        var mover = movers.FirstOrDefault(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl)) ?? movers.FirstOrDefault();
        if (mover is null)
        {
            // Without a change to tell, the first item of the list still gives the page a face.
            var face = list.Items.FirstOrDefault(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl));
            return face is null
                ? stage
                : stage with { ImageKey = face.ImageSourceUrl, ImageAlternativeText = string.Empty, Tint = services.PictureColour.GetHueStep(face.ImageSourceUrl, list.Game.Slug) };
        }

        var text = services.Text;
        return stage with
        {
            ImageKey = mover.ImageSourceUrl,
            ImageAlternativeText = mover.Name,
            Tint = services.PictureColour.GetHueStep(mover.ImageSourceUrl, list.Game.Slug),
            Number = services.Formatter.FormatPrice(mover.ReferencePrice!.Amount),
            ChangePercent = mover.ChangePercent24Hours,
            ChangeWindow = text["StageWindow"].Value,
            Note = text[isWholeList && mover == movers[0] ? "StageNoteLargest" : "StageNote", mover.Name].Value,
            Points = mover.Sparkline.Select(point => new ChartPoint(point.Date, point.Value)).ToList(),
            PointFormat = services.Formatter.PageNumberFormat,
            ActionText = text.ForGame("StageAction", GameText.WordingOf(list.Game.ShortName, mover.AttributesJson)),
            ActionUrl = ItemPath(list.Game.Slug, mover.Slug),
        };
    }

    /// <summary>The opening of a list of drawn cards: its most valuable ones as a fan, with the price and the line of the first. Null for any other list.</summary>
    private StageContent? BuildCardStage(StageContent stage, ItemListReadModel list)
    {
        var gameSlug = list.Game.Slug;
        var cards = list.Items
            .Where(item => item.ReferencePrice is not null)
            .OrderByDescending(item => item.ReferencePrice!.Amount)
            .Take(TradingCardFanViewComponent.MaximumCardCount)
            .Select(item => (Item: item, Card: CardOf(gameSlug, item, ItemPath(gameSlug, item.Slug))))
            .Where(entry => entry.Card is not null)
            .ToList();
        if (cards.Count == 0)
        {
            return null;
        }

        var (first, card) = cards[0];
        return stage with
        {
            Tint = card!.Look.Hue,
            Number = services.Formatter.FormatPrice(first.ReferencePrice!.Amount),
            ChangePercent = first.ChangePercent30Days,
            ChangeWindow = services.Text["StageWindow30Days"].Value,
            Note = first.Name,
            Points = first.Sparkline.Select(point => new ChartPoint(point.Date, point.Value)).ToList(),
            PointFormat = StageNumberFormat.Dollars,
            ActionText = services.Text.ForGame("StageAction", list.Game.ShortName),
            ActionUrl = ItemPath(gameSlug, first.Slug),
            Cards = cards.Select(entry => entry.Card! with { PriceText = services.Formatter.FormatPrice(entry.Item.ReferencePrice!.Amount) }).ToList(),
        };
    }

    private List<BreadcrumbEntry> BuildBreadcrumb(ItemListReadModel list)
    {
        var trail = new List<BreadcrumbEntry> { new(services.Text["BreadcrumbHome"].Value, "/") };
        trail.AddRange(list.Breadcrumb.Select((entry, index) =>
            new BreadcrumbEntry(entry.Name, index == list.Breadcrumb.Count - 1 ? null : entry.Path)));
        return trail;
    }

    private List<ColumnDefinition> BuildColumns(string gameSlug, bool isInGameCurrency, string? secondPriceHeading)
    {
        var text = services.Text;
        List<ColumnDefinition> columns =
        [
            new("name", text["ColumnName"].Value),
            new("rarity", text["ColumnRarity"].Value, Priority: 2),
            new("price", text["ColumnPrice"].Value, Numeric: true),
            new("change-24-hours", text["ColumnChange24Hours"].Value, Numeric: true, Priority: 2),
            new("change-7-days", text["ColumnChange7Days"].Value, Numeric: true, Priority: 2),
            new("change-30-days", text["ColumnChange30Days"].Value, Numeric: true),
            new("listings", text["ColumnListings"].Value, Numeric: true, Priority: 3),
            new("trend", text["ColumnTrend"].Value, Priority: 3),
        ];

        // The exchange inside a game counts no listings, and its items have no rarity.
        if (isInGameCurrency)
        {
            if (secondPriceHeading is not null)
            {
                columns.Insert(
                    columns.FindIndex(column => column.Key == "price") + 1,
                    new("second-price", secondPriceHeading, Numeric: true, Priority: 2));
            }

            return columns.Where(column => column.Key is not ("rarity" or "listings")).ToList();
        }

        // A price source that is not a shop has no listings either.
        return services.ItemPageOptions.Value.GamesWithOnePriceSource.Contains(gameSlug, StringComparer.Ordinal)
            ? columns.Where(column => column.Key != "listings").ToList()
            : columns;
    }
}
