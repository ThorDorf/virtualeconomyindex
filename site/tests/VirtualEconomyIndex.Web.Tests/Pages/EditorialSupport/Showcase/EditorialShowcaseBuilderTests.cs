using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Features.Content.ChartShortCodes;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ItemTileShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Seo.Routing;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;
using VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles;

namespace VirtualEconomyIndex.Web.Tests.Pages.EditorialSupport.Showcase;

public sealed class EditorialShowcaseBuilderTests
{
    private static readonly ChartPoint[] Rising = [new(new DateOnly(2026, 9, 23), 100m), new(new DateOnly(2026, 12, 22), 110m)];

    [Fact]
    public async Task The_first_related_item_of_the_catalogue_gives_picture_price_line_and_link()
    {
        var showcase = await BuildAsync(Document(["no-such-item", "redline"]), Item(110m, IndexState.Indexable));

        Assert.Equal("https://images.example/redline", showcase.ImageKey);
        Assert.Equal("$110.00", showcase.Number);
        Assert.Equal(10m, showcase.ChangePercent);
        Assert.Equal("in 90 days", showcase.ChangeWindow);
        Assert.Equal("Typical price of Redline, Field-Tested", showcase.Subject);
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 0, 0, 0, TimeSpan.Zero), showcase.UpdatedAt);
        Assert.Equal(Rising, showcase.Points);
        Assert.Equal("/cs2/items/redline/", showcase.ActionUrl);
    }

    [Theory]
    [InlineData(ContentGame.Cs2, "cs2")]
    [InlineData(ContentGame.Dota2, "dota2")]
    [InlineData(ContentGame.YuGiOh, "yu-gi-oh")]
    [InlineData(ContentGame.All, "cs2")]
    public async Task The_item_is_looked_up_in_the_game_of_the_text(ContentGame game, string expected)
    {
        var item = Item(110m, IndexState.Indexable);
        item = item with { Game = item.Game with { Slug = expected } };
        var document = Document(["redline"]);
        document = document with { FrontMatter = document.FrontMatter with { Game = game } };

        Assert.Equal($"/{expected}/items/redline/", (await BuildAsync(document, item)).ActionUrl);
        Assert.Equal($"/{expected}/items/redline/", Assert.Single(await Builder(item).BuildItemsAsync(document, CancellationToken.None)).Url);
    }

    [Fact]
    public async Task A_text_about_a_game_with_its_own_currency_shows_that_currency_and_no_dollars()
    {
        var item = Item(1_389_232_988m, IndexState.Indexable);
        item = item with { Game = item.Game with { Slug = "osrs" } };
        var document = Document(["redline"]);
        document = document with { FrontMatter = document.FrontMatter with { Game = ContentGame.Osrs } };
        var pageCurrency = new PageCurrency(new HttpContextAccessor(), new GoldGameCache(), new ConfigurationBuilder().Build());
        var builder = Builder(item, null, new EditorialShowcaseOptions(), DisplayFormatterFactory.Create(pageCurrency: pageCurrency));

        var showcase = await builder.BuildAsync(document, CancellationToken.None);
        var card = Assert.Single(await builder.BuildItemsAsync(document, CancellationToken.None));

        Assert.Equal("1.4B gp", showcase.Number);
        Assert.Equal(" gp", showcase.PointFormat.Suffix);
        Assert.Equal("OSRSCOINS", card.CurrencyCode);
        Assert.Null(pageCurrency.GameCurrencyCode);
    }

    [Fact]
    public async Task An_item_the_text_already_shows_as_a_tile_is_not_shown_again()
    {
        var document = Document(["redline"]);
        var tiles = new ItemTileBlockViewModel([new ItemGraphTileContent("Redline", "/cs2/items/redline/", null, null, 110m)], [], "Note.");
        document = document with { Body = document.Body with { Segments = [new PartialContentSegment("_Items", tiles)] } };

        Assert.Empty(await Builder(Item(110m, IndexState.Indexable)).BuildItemsAsync(document, CancellationToken.None));
    }

    [Fact]
    public async Task An_item_without_a_price_shows_neither_a_number_nor_a_line()
    {
        var showcase = await BuildAsync(Document(["redline"]), Item(null, IndexState.Indexable));

        Assert.NotNull(showcase.ImageKey);
        Assert.Null(showcase.Number);
        Assert.Null(showcase.ChangePercent);
        Assert.Empty(showcase.Points);
    }

    [Fact]
    public async Task A_line_of_a_few_days_shows_no_change()
    {
        var showcase = await BuildAsync(Document(["redline"]), Item(110m, IndexState.Indexable), new EditorialShowcaseOptions { MinimumChangeDays = 91 });

        Assert.Equal(Rising, showcase.Points);
        Assert.Null(showcase.ChangePercent);
        Assert.Null(showcase.ChangeWindow);
    }

    [Fact]
    public async Task An_item_whose_page_is_not_served_is_never_linked()
    {
        var item = Item(110m, IndexState.Hidden);
        var showcase = await BuildAsync(Document(["redline"]), item);

        Assert.NotNull(showcase.Number);
        Assert.Null(showcase.ActionUrl);
        Assert.Null(showcase.ActionText);
        Assert.Empty(await Builder(item).BuildItemsAsync(Document(["redline"]), CancellationToken.None));
    }

    [Theory]
    [InlineData(IndexState.Indexable, "/cs2/cases/redline/")]
    [InlineData(IndexState.Hidden, null)]
    public async Task A_case_leads_to_the_page_of_the_case(IndexState caseState, string? expected)
    {
        var builder = Builder(Item(110m, IndexState.Hidden), caseState);

        Assert.Equal(expected, (await builder.BuildAsync(Document(["redline"]), CancellationToken.None)).ActionUrl);
        Assert.Equal(expected, (await builder.BuildItemsAsync(Document(["redline"]), CancellationToken.None)).SingleOrDefault()?.Url);
    }

    [Fact]
    public async Task Without_an_item_the_first_chart_of_the_text_is_shown()
    {
        var document = Document([]);
        var footer = new ChartBlockIndexFooter("Base.", "/indexes/cs2-100/#constituents", "/methodology/");
        document = document with { Body = document.Body with { Segments = [new PartialContentSegment("_Chart", Chart(ChartUnit.IndexPoints, footer))] } };

        var showcase = await BuildAsync(document, null);

        Assert.Null(showcase.ImageKey);
        Assert.Equal(DisplayFormatterFactory.Create().FormatIndexValue(110m), showcase.Number);
        Assert.Equal("Chart title", showcase.Subject);
        Assert.Equal("/indexes/cs2-100/", showcase.ActionUrl);
    }

    /// <summary>The address of an article does not name its game, so the money has to come from the text.</summary>
    [Fact]
    public async Task The_number_of_a_text_about_a_game_with_its_own_money_is_in_that_money()
    {
        var document = Document([]);
        document = document with
        {
            FrontMatter = document.FrontMatter with { Game = ContentGame.Poe },
            Body = document.Body with { Segments = [new PartialContentSegment("_Chart", Chart(ChartUnit.Currency))] },
        };
        var pageCurrency = new PageCurrency(new HttpContextAccessor(), new ChaosOrbCache(), new ConfigurationBuilder().Build());
        var builder = Builder(null, null, new EditorialShowcaseOptions(), DisplayFormatterFactory.Create(pageCurrency: pageCurrency));

        var showcase = await builder.BuildAsync(document, CancellationToken.None);

        Assert.Equal("110.00 chaos", showcase.Number);
        Assert.Equal(" chaos", showcase.PointFormat.Suffix);
    }

    [Fact]
    public async Task Without_an_item_and_a_chart_the_showcase_is_empty() =>
        Assert.Equal(EditorialShowcase.Empty, await BuildAsync(Document([]), null));

    [Fact]
    public async Task A_tile_has_the_line_of_its_article_and_the_reading_time_and_an_unpublished_path_has_none()
    {
        var tile = Assert.Single(await Builder(Item(110m, IndexState.Indexable), Document(["redline"])).BuildTilesAsync(["/learn/float/", "/learn/no-such-article/"], CancellationToken.None));

        Assert.Equal("Float", tile.Content.Name);
        Assert.Equal("The description of the article.", tile.Description);
        Assert.Equal("3 minute read", tile.Content.Caption);
        Assert.Equal([100m, 110m], tile.Content.DailyCloses);
    }

    [Theory]
    [InlineData(ContentGame.Cs2, 4)]
    [InlineData(ContentGame.All, EditorialShowcase.ReadingTint)]
    public async Task A_text_without_an_item_has_the_colour_of_its_game(ContentGame game, int expected)
    {
        var document = Document([]);
        document = document with { FrontMatter = document.FrontMatter with { Game = game } };

        Assert.Equal(expected, (await BuildAsync(document, null, new EditorialShowcaseOptions { GameTints = { ["cs2"] = 4 } })).Tint);
    }

    [Fact]
    public async Task A_text_without_an_item_shows_the_drawing_of_its_address_before_the_one_of_its_game()
    {
        var options = new EditorialShowcaseOptions { GameDrawings = { ["cs2"] = "crate-blue" } };
        var ofTheGame = await Builder(null, null, options).BuildPictureAsync(Document([]), CancellationToken.None);
        options.Drawings["float"] = "gem-blue";
        var ofTheText = await BuildAsync(Document([]), null, options);

        Assert.Equal(ItemDrawing.Prefix + "crate-blue", ofTheGame.ImageKey);
        Assert.Equal(ItemDrawing.Prefix + "gem-blue", ofTheText.ImageKey);
    }

    [Fact]
    public async Task A_glossary_term_with_a_drawing_of_its_own_shows_that_and_no_item()
    {
        var term = Document(["redline"]);
        term = term with { FrontMatter = term.FrontMatter with { Type = ContentFileType.Glossary } };
        var builder = Builder(Item(110m, IndexState.Indexable), null, new EditorialShowcaseOptions { Drawings = { ["float"] = "gem-blue" } });

        Assert.Equal(ItemDrawing.Prefix + "gem-blue", (await builder.BuildPictureAsync(term, CancellationToken.None)).ImageKey);
        Assert.Null((await builder.BuildAsync(term, CancellationToken.None)).Number);
        Assert.Equal("https://images.example/redline", (await builder.BuildPictureAsync(Document(["redline"]), CancellationToken.None)).ImageKey);
    }

    [Fact]
    public async Task The_picture_of_a_text_with_an_item_is_the_picture_of_the_item() =>
        Assert.Equal("https://images.example/redline", (await Builder(Item(110m, IndexState.Indexable)).BuildPictureAsync(Document(["redline"]), CancellationToken.None)).ImageKey);

    private static Task<EditorialShowcase> BuildAsync(ContentDocument document, ItemPageReadModel? item, EditorialShowcaseOptions options) =>
        Builder(item, null, options).BuildAsync(document, CancellationToken.None);

    private static Task<EditorialShowcase> BuildAsync(ContentDocument document, ItemPageReadModel? item) => Builder(item).BuildAsync(document, CancellationToken.None);

    private static EditorialShowcaseBuilder Builder(ItemPageReadModel? item, params ContentDocument[] documents) => Builder(item, null, documents);

    private static EditorialShowcaseBuilder Builder(ItemPageReadModel? item, IndexState? caseState, params ContentDocument[] documents) =>
        Builder(item, caseState, new EditorialShowcaseOptions(), documents);

    private static EditorialShowcaseBuilder Builder(ItemPageReadModel? item, IndexState? caseState, EditorialShowcaseOptions options, params ContentDocument[] documents) =>
        Builder(item, caseState, options, DisplayFormatterFactory.Create(), documents);

    private static EditorialShowcaseBuilder Builder(
        ItemPageReadModel? item, IndexState? caseState, EditorialShowcaseOptions options, IDisplayFormatter formatter, params ContentDocument[] documents) =>
        new(
            new ArticleTestSupport.FakeDocumentService(documents, []),
            new OneItemQuery(item),
            new OneCaseQuery(caseState),
            [new ItemChartResolver()],
            new FakeItemPictureColour(),
            formatter,
            Options.Create(options),
            ArticleTestSupport.Localizer<EditorialShowcaseModule>());

    private static ContentDocument Document(IReadOnlyList<string> relatedItems)
    {
        var document = ArticleTestSupport.Article("float", "Float");
        return document with { FrontMatter = document.FrontMatter with { RelatedItems = relatedItems } };
    }

    private static ChartBlockViewModel Chart(ChartUnit unit, ChartBlockIndexFooter? footer = null) =>
        new(ChartRange.NinetyDays, [new ChartBlockChart("Chart title", "Summary.", Rising, unit, ChartRange.NinetyDays, [], null, null, footer)]);

    private static ItemPageReadModel Item(decimal? price, IndexState indexState)
    {
        var referencePrice = price is { } amount ? new PriceReadModel(amount, "USD", null, null, new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc)) : null;
        return new ItemPageReadModel(
            new ItemPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
            new ItemPageItemReadModel(1, "Redline", "redline", null, "https://images.example/redline", null, null, ItemStatus.Active, "class", ItemClassTemplate.Item, null, null, null),
            indexState,
            [],
            7,
            [Variant(7, "Field-Tested", referencePrice), Variant(8, "Well-Worn", referencePrice)],
            [],
            [],
            [],
            []);
    }

    private static ItemPageVariantReadModel Variant(int identifier, string label, PriceReadModel? referencePrice) =>
        new(identifier, "variant-" + identifier, label, null, referencePrice, null, 0, null, null, null, null, null, 0, 0m);

    /// <summary>Every game counts in gold pieces.</summary>
    private sealed class GoldGameCache : IGameSlugCache
    {
        public bool Contains(string slug) => true;

        public string? GetCurrencyCode(string slug) => "OSRSCOINS";
    }

    private sealed class ChaosOrbCache : IGameSlugCache
    {
        public bool Contains(string slug) => true;

        public string? GetCurrencyCode(string slug) => slug == "poe" ? "POECHAOS" : null;
    }

    private sealed class OneItemQuery(ItemPageReadModel? item) : IItemPageQuery
    {
        public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken) =>
            Task.FromResult(item?.Item.Slug == itemSlug && item.Game.Slug == gameSlug ? item : null);
    }

    private sealed class OneCaseQuery(IndexState? state) : IContainerPageQuery
    {
        public Task<ContainerPageReadModel?> GetAsync(string gameSlug, string containerSlug, CancellationToken cancellationToken) =>
            Task.FromResult(state is not { } indexState
                ? null
                : new ContainerPageReadModel(
                    new ContainerPageGameReadModel(1, gameSlug, "Counter-Strike 2", "CS2"),
                    new ContainerPageContainerReadModel(1, ContainerType.Case, null, 1, "Redline", containerSlug, null, null, null, ItemStatus.Active),
                    indexState,
                    null,
                    null,
                    [],
                    null,
                    [],
                    []));
    }

    private sealed class ItemChartResolver : IShortCodeResolver
    {
        public bool CanResolve(ShortCodeInvocation invocation) => invocation.Name == "chart";

        public ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ShortCodeResult?>(new BlockShortCodeResult("_Chart", Chart(ChartUnit.Currency)));
    }
}
