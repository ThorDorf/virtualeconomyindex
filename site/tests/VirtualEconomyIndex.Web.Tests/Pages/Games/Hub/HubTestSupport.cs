using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Routing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.AllItems.List;
using VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

internal sealed class FakeGameHubQuery(params GameHubReadModel[] hubs) : IGameHubQuery
{
    public Task<GameHubReadModel?> GetAsync(string gameSlug, CancellationToken cancellationToken) =>
        Task.FromResult(hubs.FirstOrDefault(hub => hub.Game.Slug == gameSlug));
}

/// <summary>Every page is Indexable except the given Hidden paths.</summary>
internal sealed class FixedIndexStates(params string[] hiddenPaths) : IPageIndexStateResolver
{
    public Task<IndexState> ResolveAsync(string urlPath, CancellationToken cancellationToken) =>
        Task.FromResult(hiddenPaths.Contains(urlPath, StringComparer.Ordinal) ? IndexState.Hidden : IndexState.Indexable);
}

internal sealed class FailingGameListQuery : IGameListQuery
{
    public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) => throw new InvalidOperationException("No database.");
}

internal sealed class FixedGameListQuery(params GameListEntryReadModel[] games) : IGameListQuery
{
    public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) => Task.FromResult(new GameListReadModel(games));
}

/// <summary>One category has a most expensive item, the others have none.</summary>
internal sealed class FakeMostValuableItemQuery : IMostValuableItemQuery
{
    public Task<IReadOnlyDictionary<string, MostValuableItemReadModel>> GetAsync(string gameSlug, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, MostValuableItemReadModel>>(new Dictionary<string, MostValuableItemReadModel>(StringComparer.Ordinal)
        {
            ["rifles"] = new("rifles", "Rifle | Gold Finish", 1234m),
        });
}

internal sealed class FixedItemListQuery(IReadOnlyList<ItemListItemReadModel> items) : IItemListQuery
{
    public Task<ItemListReadModel?> GetAsync(
        string gameSlug, string? categoryPath, ItemListFilter filter, ItemListSort sort, PagedRequest page, CancellationToken cancellationToken) =>
        Task.FromResult<ItemListReadModel?>(new ItemListReadModel(new ItemListGameReadModel(3, gameSlug, "Sample Game", "SG"), null, [], items, items.Count));
}

internal sealed class FakeIndexPageQuery(params IndexPageReadModel[] pages) : IIndexPageQuery
{
    public Task<IndexPageReadModel?> GetAsync(string indexSlug, CancellationToken cancellationToken) =>
        Task.FromResult(pages.FirstOrDefault(page => page.Index.Slug == indexSlug));
}

internal sealed class FixedIndexListQuery(params IndexListEntryReadModel[] indexes) : IIndexListQuery
{
    public Task<IndexListReadModel> GetAsync(CancellationToken cancellationToken) => Task.FromResult(new IndexListReadModel(indexes));
}

/// <summary>Answers a rising series that ends on the last day asked for, and records the window.</summary>
internal sealed class FakeIndexValuesQuery(int pointCount = 10) : IIndexValuesQuery
{
    public short? RequestedIdentifier { get; private set; }

    public DateTime? RequestedFromUtc { get; private set; }

    public DateTime? RequestedToUtc { get; private set; }

    public IndexValueGranularity? RequestedGranularity { get; private set; }

    public Task<IndexValuesReadModel?> GetAsync(
        short indexIdentifier, DateTime fromUtc, DateTime toUtc, IndexValueGranularity granularity, CancellationToken cancellationToken)
    {
        RequestedIdentifier = indexIdentifier;
        RequestedFromUtc = fromUtc;
        RequestedToUtc = toUtc;
        RequestedGranularity = granularity;
        var values = Enumerable.Range(0, pointCount)
            .Select(day => new IndexValuePointReadModel(toUtc.Date.AddDays(day - pointCount + 1), 1000m + day, null, null, null, 100m, true))
            .ToList();
        return Task.FromResult<IndexValuesReadModel?>(new IndexValuesReadModel(indexIdentifier, granularity, values));
    }
}

internal sealed class FakeMarketMapQuery(params MarketMapItemReadModel[] items) : IMarketMapQuery
{
    public Task<IReadOnlyList<MarketMapItemReadModel>> GetAsync(string gameSlug, int maximumItemCount, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<MarketMapItemReadModel>>(items);
}

internal static class HubSamples
{
    public const string GameSlug = "sample-game";

    public const string IndexSlug = "sample-index";

    public const string MarketCapitalisationSlug = "cs2-market-capitalisation";

    public static readonly GameListEntryReadModel Game = new(3, GameSlug, "Sample Game", "SG", 1234);

    /// <summary>The page's own index, another one, and one that has no value yet.</summary>
    public static readonly IndexListEntryReadModel[] IndexList =
    [
        ListEntry(9, IndexSlug, "Sample Index", 1044.5m),
        ListEntry(10, "other-index", "Other Index", 980m),
        ListEntry(11, "new-index", "New Index", null),
    ];

    public static GameHubReadModel Hub(
        IReadOnlyList<GameHubIndexReadModel>? indexes = null,
        IReadOnlyList<GameHubCapitalisationPointReadModel>? capitalisation = null) => new(
        new GameHubGameReadModel(3, GameSlug, "Sample Game"),
        [
            new GameHubCategoryReadModel("rifles", "Rifles", 40, 1),
            new GameHubCategoryReadModel("rifles/long", "Long rifles", 12, 2),
            new GameHubCategoryReadModel("knives", "Knives", 1, 1),
            new GameHubCategoryReadModel("empty", "Empty", 0, 1),
        ],
        indexes ?? [new GameHubIndexReadModel(IndexSlug, "Sample Index", 1044.5m, 1000m, 4.45m)],
        capitalisation ?? [new GameHubCapitalisationPointReadModel(new DateOnly(2026, 12, 19), 4_210_000_000m)],
        [],
        [],
        [],
        []);

    private static IndexListEntryReadModel ListEntry(short identifier, string slug, string name, decimal? currentValue) => new(
        identifier, slug, name, GameSlug, currentValue, new DateTime(2026, 12, 20, 14, 0, 0, DateTimeKind.Utc), null, null, null, null, []);

    /// <summary>An item of the market map whose price and listed value follow its rank.</summary>
    public static MarketMapItemReadModel MarketItem(int rank, decimal? change7 = null, decimal? change30 = null, decimal? change90 = null) => new(
        "Rifle | Finish " + rank,
        $"/sample-game/items/item-{rank}/",
        null,
        "image-key-" + rank,
        "Long rifles",
        null,
        new PriceReadModel(1000m - rank, "USD", null, null, new DateTime(2026, 12, 20, 14, 0, 0, DateTimeKind.Utc)),
        100_000m - rank,
        change7,
        change30,
        change90,
        null,
        "rifles/long");

    public static IndexPageReadModel IndexPage(
        string slug = IndexSlug,
        IndexState state = IndexState.Indexable,
        decimal? currentValue = 1044.5m,
        IndexPageCloseReadModel? close = null,
        bool withClose = true,
        IReadOnlyList<IndexPageConstituentReadModel>? constituents = null,
        string? methodologyPath = "/methodology/sample-index/") => new(
        new IndexPageIndexReadModel(9, slug, "Sample Index", GameSlug, 1000m, new DateOnly(2026, 9, 18), currentValue, new DateTime(2026, 12, 20, 14, 0, 0, DateTimeKind.Utc), 1040m),
        state,
        constituents ??
        [
            new IndexPageConstituentReadModel(1, 71, "Item One", "item-one", "Field-Tested", "field-tested", 0.05m, new PriceReadModel(31.2m, "USD", null, null, new DateTime(2026, 12, 20, 14, 0, 0, DateTimeKind.Utc)), -1.25m) { PagePath = "/sample-game/items/item-one/", ImageSourceUrl = "https://example.invalid/item-one.png" },
            new IndexPageConstituentReadModel(2, 72, "Item Two", "item-two", string.Empty, "default", 0.025m, null, null) { PagePath = "/sample-game/cases/item-two/" },
        ],
        new IndexPageStatisticsReadModel(1.5m, null, null, 1100.25m, new DateOnly(2026, 11, 2), 980m, new DateOnly(2026, 10, 3), 2, new DateOnly(2026, 12, 1), 90),
        withClose ? close ?? new IndexPageCloseReadModel(1042.37m, new DateOnly(2026, 12, 19)) : null,
        methodologyPath,
        [new IndexPageOtherIndexReadModel("other-index", "Other Index")]);
}

/// <summary>The real Web host with fake read models and no database.</summary>
internal sealed class HubTestHost : IDisposable
{
    private readonly HostingWebApplicationFactory baseFactory;
    private readonly WebApplicationFactory<Program> factory;

    public HubTestHost(
        GameHubReadModel? hub = null,
        IndexPageReadModel? indexPage = null,
        FakeIndexValuesQuery? values = null,
        IReadOnlyDictionary<string, string?>? settings = null,
        IReadOnlyList<ItemListItemReadModel>? items = null,
        MarketMapItemReadModel[]? marketItems = null,
        IReadOnlyList<GameShowpieceReadModel>? showpieces = null,
        Action<IServiceCollection>? configureServices = null)
    {
        baseFactory = new HostingWebApplicationFactory(additionalSettings: settings);
        factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IGameListQuery>();
            services.AddScoped<IGameListQuery>(_ => new FixedGameListQuery(HubSamples.Game));
            services.RemoveAll<IGameSlugCache>();
            services.AddSingleton<IGameSlugCache>(new FixedGameSlugCache());
            services.RemoveAll<IContentDocumentService>();
            services.AddSingleton<IContentDocumentService>(new FakeContentDocumentService());
            services.RemoveAll<IGameHubQuery>();
            services.AddScoped<IGameHubQuery>(_ => hub is null ? new FakeGameHubQuery() : new FakeGameHubQuery(hub));
            services.RemoveAll<IAllItemsPageQuery>();
            services.AddScoped<IAllItemsPageQuery>(_ => new FixedAllItemsPageQuery(totalCount: 1));
            services.RemoveAll<IItemListQuery>();
            services.AddScoped<IItemListQuery>(_ => new FixedItemListQuery(items ?? []));
            services.RemoveAll<IMostValuableItemQuery>();
            services.AddScoped<IMostValuableItemQuery, FakeMostValuableItemQuery>();
            services.RemoveAll<IGameShowpieceQuery>();
            services.AddScoped<IGameShowpieceQuery>(_ => new FakeGameShowpieceQuery(showpieces ?? []));
            services.RemoveAll<IMarketMapQuery>();
            services.AddScoped<IMarketMapQuery>(_ => new FakeMarketMapQuery(marketItems ?? []));
            services.RemoveAll<IPageIndexStateResolver>();
            services.AddScoped<IPageIndexStateResolver>(_ => new FixedIndexStates());
            services.RemoveAll<IIndexPageQuery>();
            services.AddScoped<IIndexPageQuery>(_ => indexPage is null ? new FakeIndexPageQuery() : new FakeIndexPageQuery(indexPage));
            services.RemoveAll<IIndexListQuery>();
            services.AddScoped<IIndexListQuery>(_ => new FixedIndexListQuery(HubSamples.IndexList));
            services.RemoveAll<IIndexValuesQuery>();
            services.AddScoped<IIndexValuesQuery>(_ => values ?? new FakeIndexValuesQuery());
            configureServices?.Invoke(services);
        }));
    }

    public async Task<HttpStatusCode> GetStatusAsync(string path)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        return response.StatusCode;
    }

    public async Task<IDocument> GetAsync(string path)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path} returned {(int)response.StatusCode}: {html}");
        return await new HtmlParser().ParseDocumentAsync(html);
    }

    public void Dispose()
    {
        factory.Dispose();
        baseFactory.Dispose();
    }

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
}

internal sealed class FixedGameSlugCache : IGameSlugCache
{
    public bool Contains(string slug) => string.Equals(slug, HubSamples.GameSlug, StringComparison.Ordinal);
}
