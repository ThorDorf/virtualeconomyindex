using System.Globalization;
using System.Resources;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.TradingCardLists.List;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.TradingCardLists.List;

public sealed class TradingCardListReaderTests
{
    private readonly FakeQuery query = new();
    private readonly TradingCardListOptions options = new() { CardCount = 3, MinimumCardCount = 2, ReadFactor = 2 };

    public TradingCardListReaderTests()
    {
        options.Games["cards"] = new Dictionary<string, TradingCardListDefinition>(StringComparer.Ordinal)
        {
            ["cheap"] = new() { SortOrder = 2, Sort = ItemListSort.CategoryOrder, MaximumPrice = 20m, OnePerSet = true },
            ["rising"] = new() { SortOrder = 1, Sort = ItemListSort.Change30DaysDescending, MinimumPrice = 10m, MaximumChangePercent = 150m, MinimumChangedDays = 2 },
        };
    }

    [Fact]
    public async Task ARisingCardRoseAndChangedOnSeveralDays()
    {
        query.Items.AddRange([Card("steady", 40m, 1m, 2m, 3m), Card("one-sale", 90m, 1m, 1m, 9m), Card("small", 5m, 3m, 2m, 4m), Card("falling", -5m, 3m, 2m, 1m)]);

        var list = await CreateReader().ReadAsync("cards", "rising", CancellationToken.None);

        Assert.Equal(["steady", "small"], list!.Cards.Select(card => card.Slug));
        Assert.Equal(new ItemListFilter(null, 10m, null) { WithoutSealedProducts = true, MaximumChangePercent30Days = 150m, IsFixed = true }, query.LastFilter);
        Assert.Equal(6, query.LastPage!.PageSize);
    }

    [Fact]
    public async Task AListIsCutToItsLengthAndANearlyEmptyOneIsNotFound()
    {
        query.Items.AddRange([Card("one", null, 1m), Card("two", null, 1m), Card("three", null, 1m), Card("four", null, 1m)]);
        Assert.Equal(3, (await CreateReader().ReadAsync("cards", "cheap", CancellationToken.None))!.Cards.Count);
        Assert.True(query.LastFilter!.OnlyDearestOfCategory);

        query.Items.RemoveRange(1, 3);
        Assert.Null(await CreateReader().ReadAsync("cards", "cheap", CancellationToken.None));
        Assert.Null(await CreateReader().ReadAsync("cards", "no-such-list", CancellationToken.None));
        Assert.Null(await CreateReader().ReadAsync("no-such-game", "cheap", CancellationToken.None));
    }

    [Fact]
    public void TheListsOfAGameComeInTheirOrder()
    {
        Assert.Equal(["rising", "cheap"], CreateReader().SlugsOf("cards"));
        Assert.Empty(CreateReader().SlugsOf("cs2"));
    }

    [Theory]
    [InlineData("cards", "rising", true)]
    [InlineData("cards", "prayer-training", false)]
    [InlineData("osrs", "rising", false)]
    public void OnlyTheAddressOfAConfiguredListMatches(string gameSlug, string listSlug, bool isMatch) => Assert.Equal(
        isMatch,
        new TradingCardListRouteConstraint(Options.Create(options)).Match(
            null, null, "listSlug", new RouteValueDictionary { ["gameSlug"] = gameSlug, ["listSlug"] = listSlug }, RouteDirection.IncomingRequest));

    [Fact]
    public void EveryConfiguredListHasItsTexts()
    {
        using var factory = new HostingWebApplicationFactory();
        var configured = ((IConfiguration)factory.Services.GetService(typeof(IConfiguration))!).GetSection(TradingCardListOptions.SectionName).Get<TradingCardListOptions>()!;
        var texts = new ResourceManager("VirtualEconomyIndex.Web.Resources.Pages.TradingCardLists.List.TradingCardListModel", typeof(TradingCardListModel).Assembly);

        Assert.NotEmpty(configured.Games);
        Assert.All(configured.Games.Values.SelectMany(lists => lists.Keys).Distinct(), listSlug =>
            Assert.All(
                ["Choice", "TileNote", "Heading", "Introduction", "PageTitle", "PageDescription", "Note"],
                part => Assert.False(string.IsNullOrEmpty(texts.GetString($"{listSlug}.{part}", CultureInfo.InvariantCulture)), $"{listSlug}.{part} has no text.")));
    }

    private TradingCardListReader CreateReader() => new(query, Options.Create(options));

    private static ItemListItemReadModel Card(string slug, decimal? change, params decimal[] closes) => new(
        slug, slug, null, null, null, null, new PriceReadModel(closes[^1], "USD", null, null, DateTime.UnixEpoch), null, null, change, 1, 0, 0m,
        [.. closes.Select((close, day) => new SparklinePointReadModel(new DateOnly(2026, 12, 1).AddDays(day), close))]);

    private sealed class FakeQuery : IItemListQuery
    {
        public List<ItemListItemReadModel> Items { get; } = [];

        public ItemListFilter? LastFilter { get; private set; }

        public PagedRequest? LastPage { get; private set; }

        public Task<ItemListReadModel?> GetAsync(
            string gameSlug, string? categoryPath, ItemListFilter filter, ItemListSort sort, PagedRequest page, CancellationToken cancellationToken)
        {
            (LastFilter, LastPage) = (filter, page);
            return Task.FromResult<ItemListReadModel?>(new ItemListReadModel(new ItemListGameReadModel(1, gameSlug, "Cards", "Cards"), null, [], [.. Items], Items.Count));
        }
    }
}
