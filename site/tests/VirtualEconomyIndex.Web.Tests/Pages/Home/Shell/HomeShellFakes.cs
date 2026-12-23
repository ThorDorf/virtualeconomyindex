using System.Text.Json.Nodes;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Organization;

namespace VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

internal sealed class FakeGameShowpieceQuery(IReadOnlyList<GameShowpieceReadModel> showpieces) : IGameShowpieceQuery
{
    public Task<IReadOnlyList<GameShowpieceReadModel>> GetAsync(CancellationToken cancellationToken) => Task.FromResult(showpieces);
}

/// <summary>One tile per path, with the path as its name.</summary>
internal sealed class FakeEditorialShowcaseBuilder : IEditorialShowcaseBuilder
{
    public Task<EditorialShowcase> BuildAsync(ContentDocument document, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<EditorialPicture> BuildPictureAsync(ContentDocument document, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyList<ItemGridEntry>> BuildItemsAsync(ContentDocument document, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyList<EditorialTile>> BuildTilesAsync(IEnumerable<string> urlPaths, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<EditorialTile>>([.. urlPaths.Select(path => new EditorialTile(new ItemGraphTileContent(path, path), "Description"))]);
}

internal sealed class FakeGameListQuery(params GameListEntryReadModel[] games) : IGameListQuery
{
    public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) => Task.FromResult(new GameListReadModel(games));
}

/// <summary>Answers the given overview; without one, an empty market as before the first snapshot.</summary>
internal sealed class FakeHomePageQuery(HomePageReadModel? overview = null) : IHomePageQuery
{
    public Task<HomePageReadModel> GetAsync(CancellationToken cancellationToken) =>
        Task.FromResult(overview ?? new HomePageReadModel([], [], [], [], [], [], 0, 0));
}

/// <summary>Every picture is neutral but those of the third and the fourth item.</summary>
internal sealed class FakePictureColour : IItemPictureColour
{
    public int? GetHueStep(string? imageSourceUrl) => HasClearColour(imageSourceUrl) ? 1 : null;

    public bool HasClearColour(string? imageSourceUrl) => imageSourceUrl is "image-key-3" or "image-key-4";

    public bool IsFramed(string? imageSourceUrl) => false;

    public int? GetHueStep(string? imageSourceUrl, string gameSlug) => GetHueStep(imageSourceUrl);
}

/// <summary>Answers no history, as in the first days of the site.</summary>
internal sealed class FakePriceHistoryQuery : IPriceHistoryQuery
{
    public int? RequestedVariantIdentifier { get; private set; }

    public Task<PriceHistoryReadModel?> GetAsync(
        int variantIdentifier, short? marketplaceIdentifier, DateTime fromUtc, DateTime toUtc, PriceHistoryGranularity granularity, CancellationToken cancellationToken)
    {
        RequestedVariantIdentifier = variantIdentifier;
        return Task.FromResult<PriceHistoryReadModel?>(null);
    }
}

/// <summary>Read models of a filled home page.</summary>
internal static class HomePageSamples
{
    private static readonly DateTime ObservedAtUtc = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

    public static HomePageTopItemReadModel TopItem(int rank, bool hasImage = true) =>
        new(rank, "cs2", $"Item {rank}", $"item-{rank}", null, hasImage ? $"image-key-{rank}" : null, Price(1000 - rank), 1.5m, -2.5m, null, 5000, VariantIdentifier: rank);

    public static HomePageMoverReadModel Mover(int position, string itemSlug, decimal changePercent) =>
        new(position, "cs2", $"Mover {itemSlug}", itemSlug, "Field-Tested", "field-tested", Price(12.34m), changePercent, IsVariantPageServed: true, ImageSourceUrl: "image-key-" + itemSlug);

    public static HomePageIndexReadModel Index(params decimal[] dailyCloses) =>
        new("cs2-100", "VEI CS2 100", 1042.37m, 1038.11m, 0.4m, dailyCloses
            .Select((value, day) => new SparklinePointReadModel(new DateOnly(2026, 12, 1).AddDays(day), value))
            .ToList());

    public static HomePageReadModel Overview(IReadOnlyList<HomePageTopItemReadModel> topItems) =>
        new(
            [new HomePageGameReadModel(7, "cs2", "Counter-Strike 2", 1200, 4_210_000_000m, -0.7m)],
            [Index(1000, 1020, 1010, 1015, 1012, 1018, 1021)],
            [Mover(1, "item-1", 3.5m)],
            [Mover(1, "unknown-item", -4.5m)],
            topItems,
            [],
            29524,
            10);

    private static PriceReadModel Price(decimal amount) => new(amount, "USD", null, null, ObservedAtUtc);
}

internal sealed class FakeContentDocumentService(params ContentSummary[] articles) : IContentDocumentService
{
    public ContentType? RequestedType { get; private set; }

    public int? RequestedPage { get; private set; }

    public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) => Task.FromResult<ContentDocument?>(null);

    public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken)
    {
        RequestedType = contentType;
        RequestedPage = pageNumber;
        return Task.FromResult<IReadOnlyList<ContentSummary>>(contentType == ContentType.Article ? articles : []);
    }
}

internal sealed class FakeSectionLoader : IPageSectionLoader<HomePageContext>
{
    public HomePageContext? ReceivedContext { get; private set; }

    public Task<IReadOnlyList<RenderedPageSection>> LoadAsync(HomePageContext context, CancellationToken cancellationToken)
    {
        ReceivedContext = context;
        return Task.FromResult<IReadOnlyList<RenderedPageSection>>([]);
    }
}

internal sealed class FakePagePatternBuilder : IPagePatternBuilder
{
    public string BuildTitle(PagePatternType type, IReadOnlyDictionary<string, string> values, int pageNumber = 1) => throw new NotSupportedException();

    public string FinishHandWrittenTitle(string title, int pageNumber = 1) => "finished:" + title;

    public string BuildDescription(PagePatternType type, IReadOnlyDictionary<string, string> values) => throw new NotSupportedException();

    public string BuildHeading(PagePatternType type, IReadOnlyDictionary<string, string> values) => throw new NotSupportedException();
}

internal sealed class FakeOrganizationNodeBuilder : IOrganizationNodeBuilder
{
    public IReadOnlyList<JsonObject> Build() =>
    [
        new JsonObject { ["@type"] = "Organization" },
        new JsonObject { ["@type"] = "WebSite" },
    ];
}

/// <summary>Returns the key as the text, so a test sees which key a page reads.</summary>
internal sealed class KeyLocalizer<T> : IStringLocalizer<T>
{
    public LocalizedString this[string name] => new(name, name);

    public LocalizedString this[string name, params object[] arguments] => new(name, name);

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
}

internal sealed class KeyLocalizerFactory : IStringLocalizerFactory
{
    public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer<object>();

    public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer<object>();
}

/// <summary>Registers a game menu entry for each hub path given, as the game hub feature does once it is built.</summary>
internal sealed class FakeGameHubNavigationEntryProvider(params string[] hubPaths) : INavigationEntryProvider
{
    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(hubPaths
            .Select((path, index) => new NavigationEntry(NavigationArea.HeaderGameMenu, "Game", typeof(FakeGameHubNavigationEntryProvider), path, index, null))
            .ToList());
}

/// <summary>Registers the header entry of the article hub, as the article pages do once they are published.</summary>
internal sealed class FakeArticleHubNavigationEntryProvider : INavigationEntryProvider
{
    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
            [new NavigationEntry(NavigationArea.Header, "Learn", typeof(FakeArticleHubNavigationEntryProvider), NavigationServiceExtensions.ArticleHubPath, 0, null)]);
}

/// <summary>Answers each area with the entries of the given providers, without a cache.</summary>
internal sealed class FakeNavigationService(params INavigationEntryProvider[] providers) : INavigationService
{
    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(NavigationArea area, CancellationToken cancellationToken)
    {
        var entries = new List<NavigationEntry>();
        foreach (var provider in providers)
        {
            entries.AddRange((await provider.GetEntriesAsync(cancellationToken)).Where(entry => entry.Area == area));
        }

        return entries;
    }
}
