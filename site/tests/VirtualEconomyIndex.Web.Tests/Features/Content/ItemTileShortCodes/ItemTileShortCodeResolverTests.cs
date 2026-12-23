using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Features.Content.ItemTileShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Tests.Hosting;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using InlineFakes = VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.ItemTileShortCodes;

public sealed class ItemTileShortCodeResolverTests
{
    private const int HistoryDays = 90;

    private const string CardAttributes = """{"cardName":"Umbreon VMAX (Alternate Art Secret)","number":"215/203","setName":"Evolving Skies","rarity":"Secret Rare","cardType":"Darkness"}""";

    private static readonly TradingCardOptions CardOptions = new() { Games = { ["cs2"] = new TradingCardGameOptions() } };

    [Fact]
    public async Task Picked_items_keep_their_order_and_link_to_their_pages()
    {
        var block = await ResolveBlockAsync(["pick", "awp-asiimov", "ak-47-redline"]);

        Assert.Equal(["/cs2/items/awp-asiimov/", "/cs2/items/ak-47-redline/"], block.Tiles.Select(tile => tile.Url));
        Assert.All(block.Tiles, tile => Assert.Equal(20m, tile.Price));
        Assert.All(block.Tiles, tile => Assert.Equal("AK-47 | Redline", tile.Name));
    }

    [Fact]
    public async Task A_picked_variant_shows_its_own_price_and_name()
    {
        var tile = Assert.Single((await ResolveBlockAsync(["pick", "ak-47-redline/well-worn"])).Tiles);

        Assert.Equal(9m, tile.Price);
        Assert.Equal("AK-47 | Redline (well-worn)", tile.Name);
    }

    [Fact]
    public async Task Unknown_items_and_items_without_a_price_are_left_out()
    {
        var block = await ResolveBlockAsync(["pick", "no-such-item", "without-price", "hidden-item", "ak-47-redline"]);

        Assert.Equal("/cs2/items/ak-47-redline/", Assert.Single(block.Tiles).Url);
    }

    [Fact]
    public async Task A_case_links_to_its_own_kind_of_page() =>
        Assert.Equal("/cs2/cases/kilowatt-case/", Assert.Single((await ResolveBlockAsync(["pick", "kilowatt-case"])).Tiles).Url);

    [Theory]
    [InlineData("most-expensive", "knives", PriceRankingDirection.MostExpensive, "knives", null)]
    [InlineData("cheapest", "all", PriceRankingDirection.Cheapest, null, null)]
    [InlineData("most-expensive-named", "Blue-Eyes White Dragon", PriceRankingDirection.MostExpensive, null, "Blue-Eyes White Dragon")]
    public async Task A_ranking_asks_for_the_same_items_as_the_table(string kind, string argument, PriceRankingDirection direction, string? category, string? namePart)
    {
        var ranking = new FakePriceRankingQuery();

        var block = await ResolveBlockAsync([kind, argument, "6"], ranking);

        Assert.Equal(new PriceRankingRequest("cs2", category, direction, new TableShortCodeOptions().MinimumMarketplaceCount("cs2"), 6, namePart), ranking.Requested);
        Assert.Equal("AK-47 | Redline (field-tested)", Assert.Single(block.Tiles).Name);
    }

    [Fact]
    public async Task No_more_tiles_are_asked_for_than_the_configuration_allows()
    {
        var ranking = new FakePriceRankingQuery();

        await ResolveBlockAsync(["cheapest", "all", "100"], ranking);

        Assert.Equal(new ItemTileShortCodeOptions().MaximumTileCount, ranking.Requested!.ItemCount);
    }

    [Theory]
    [InlineData(7, true)]
    [InlineData(6, false)]
    public async Task A_history_of_a_few_days_draws_no_graph(int days, bool hasGraph)
    {
        var block = await ResolveBlockAsync(["pick", "ak-47-redline"], historyDays: days);
        var tile = Assert.Single(block.Tiles);

        Assert.Equal(hasGraph ? days : null, tile.DailyCloses?.Count);
        Assert.Equal(hasGraph, tile.ChangePercent is not null);
        Assert.Equal(hasGraph, block.Note.Contains("90 days", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Trading_cards_are_drawn_as_cards_and_other_items_are_not()
    {
        var card = Assert.Single((await ResolveBlockAsync(["pick", "drawn-card"])).Cards);

        Assert.Equal("Umbreon VMAX", card.Card.Name);
        Assert.Equal("/cs2/items/drawn-card/", card.Card.Url);
        Assert.Equal(20m, card.Price);
        Assert.Empty((await ResolveBlockAsync(["pick", "drawn-card", "ak-47-redline"])).Cards);
    }

    [Theory]
    [InlineData("pick", "no-such-item")]
    [InlineData("cheapest", "knives")]
    [InlineData("cheapest", "knives", "0")]
    [InlineData("cheapest", "knives", "many")]
    [InlineData("prettiest", "knives", "6")]
    [InlineData("pick")]
    public async Task Nothing_to_show_gives_no_block(params string[] arguments) => Assert.Null(await ResolveAsync(arguments));

    [Fact]
    public void The_host_has_exactly_one_resolver_for_item_tiles()
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var invocation = new ShortCodeInvocation("items", ["cheapest", "knives", "6"], IsBlock: true);

        Assert.Single(scope.ServiceProvider.GetServices<IShortCodeResolver>(), resolver => resolver.CanResolve(invocation));
    }

    private static async Task<ItemTileBlockViewModel> ResolveBlockAsync(string[] arguments, FakePriceRankingQuery? ranking = null, int historyDays = 400) =>
        Assert.IsType<ItemTileBlockViewModel>(Assert.IsType<BlockShortCodeResult>(await ResolveAsync(arguments, ranking, historyDays)).Model);

    private static async Task<ShortCodeResult?> ResolveAsync(string[] arguments, FakePriceRankingQuery? ranking = null, int historyDays = 400)
    {
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
            .BuildServiceProvider();
        var resolver = new ItemTileShortCodeResolver(
            ranking ?? new FakePriceRankingQuery(),
            new FakeItems(),
            new InlineFakes.FakeContainerPageQuery(ContainerPage(null)),
            new FakePriceHistory(historyDays),
            new FakePictureColour(),
            new TradingCardFactory(Microsoft.Extensions.Options.Options.Create(CardOptions), new ItemImageUrlProvider(Microsoft.Extensions.Options.Options.Create(new ItemImageOptions { SteamBaseUrl = "https://images.example.test/" }))),
            provider.GetRequiredService<IStringLocalizer<ItemTileShortCodesModule>>(),
            Microsoft.Extensions.Options.Options.Create(new ItemTileShortCodeOptions()),
            Microsoft.Extensions.Options.Options.Create(new TableShortCodeOptions()),
            Microsoft.Extensions.Options.Options.Create(new ChartSeriesOptions { MaximumDays = HistoryDays }),
            Clock);
        return await resolver.ResolveAsync(new ShortCodeInvocation("items", arguments, IsBlock: true), GameContext, CancellationToken.None);
    }

    private sealed class FakeItems : IItemPageQuery
    {
        public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken)
        {
            if (itemSlug == "no-such-item")
            {
                return Task.FromResult<ItemPageReadModel?>(null);
            }

            var price = itemSlug == "without-price" ? null : Price(20m);
            var page = ItemPage(Variant(6, "well-worn", Price(9m)), Variant(7, "field-tested", price));
            return Task.FromResult<ItemPageReadModel?>(page with
            {
                Item = page.Item with
                {
                    Slug = itemSlug,
                    AttributesJson = itemSlug == "drawn-card" ? CardAttributes : page.Item.AttributesJson,
                },
                DefaultVariantIdentifier = 7,
                IndexState = itemSlug is "hidden-item" or "kilowatt-case" ? IndexState.Hidden : IndexState.NoIndex,
            });
        }
    }

    private sealed class FakePriceRankingQuery : IPriceRankingQuery
    {
        public PriceRankingRequest? Requested { get; private set; }

        public Task<PriceRankingReadModel?> GetAsync(PriceRankingRequest request, CancellationToken cancellationToken)
        {
            Requested = request;
            return Task.FromResult<PriceRankingReadModel?>(new PriceRankingReadModel(
                "Knives",
                [new PriceRankingRowReadModel("AK-47 | Redline", "Field-Tested", "ak-47-redline", "field-tested", null, Price(20m), null, null, null, 3, null)]));
        }
    }

    private sealed class FakePriceHistory(int days) : IPriceHistoryQuery
    {
        public Task<PriceHistoryReadModel?> GetAsync(
            int variantIdentifier, short? marketplaceIdentifier, DateTime fromUtc, DateTime toUtc, PriceHistoryGranularity granularity, CancellationToken cancellationToken) =>
            Task.FromResult<PriceHistoryReadModel?>(new PriceHistoryReadModel(variantIdentifier, null, granularity, [.. Enumerable.Range(0, days).Reverse().Select(age =>
                new PriceHistoryPointReadModel(Now.UtcDateTime.Date.AddDays(-age), 10m, 10m, 10m, 10m + (age % 7), null, false))]));
    }

    private sealed class FakePictureColour : IItemPictureColour
    {
        public bool IsFramed(string? imageSourceUrl) => false;

        public int? GetHueStep(string? imageSourceUrl) => null;

        public int? GetHueStep(string? imageSourceUrl, string gameSlug) => null;

        public bool HasClearColour(string? imageSourceUrl) => false;
    }
}
