using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Pages.Movers.List;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Movers.List;

/// <summary>Fakes and builders of the movers page tests; the pattern builder, the formatter and the localisers are the real ones.</summary>
internal static class MoversTestSupport
{
    public static readonly DateTime CalculatedAtUtc = new(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

    public static readonly ServiceProvider Services = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddSingleton<IPagePatternBuilder, PagePatternBuilder>()
        .BuildServiceProvider();

    public static MoversRowReadModel Row(int position, string variantLabel = "Field-Tested", string variantSlug = "field-tested") =>
        new(position, position, "AK-47 | Redline", "ak-47-redline", variantLabel, variantSlug, null, null,
            new PriceReadModel(12.50m, "USD", null, null, CalculatedAtUtc), 10m, 25m, 80);

    public static MoversReadModel Read(MoversDirection direction, params MoversRowReadModel[] rows) =>
        new(new MoversGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"), MoversWindowKeys.Hours24, direction, rows.Length == 0 ? null : CalculatedAtUtc, rows);

    public static T Create<T>(
        Func<IMoversQuery, IPageIndexStateResolver, IPagePatternBuilder, IItemListNodeBuilder, IOptions<MoversListOptions>, T> create,
        IMoversQuery query,
        IndexState state = IndexState.Indexable,
        string queryString = "",
        int listSize = 50)
        where T : PageModel
    {
        var model = create(
            query,
            new FakeResolver(state),
            Services.GetRequiredService<IPagePatternBuilder>(),
            new FakeItemListNodeBuilder(),
            Options.Create(new MoversListOptions { ListSize = listSize }));
        model.PageContext = new PageContext
        {
            HttpContext = new DefaultHttpContext { Request = { QueryString = new QueryString(queryString) } },
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
        return model;
    }

    public static GainersModel Gainers(IMoversQuery query, IndexState state = IndexState.Indexable, string queryString = "", int listSize = 50) =>
        Create(
            (movers, resolver, patterns, nodes, options) => new GainersModel(
                movers, resolver, patterns, nodes, DisplayFormatterFactory.Create(), new FakeItemPictureColour(), options,
                Services.GetRequiredService<IStringLocalizer<MoversPageModelBase>>()),
            query, state, queryString, listSize);

    public static LosersModel Losers(IMoversQuery query) =>
        Create(
            (movers, resolver, patterns, nodes, options) => new LosersModel(
                movers, resolver, patterns, nodes, DisplayFormatterFactory.Create(), new FakeItemPictureColour(), options,
                Services.GetRequiredService<IStringLocalizer<MoversPageModelBase>>()),
            query);

    /// <summary>Answers every window with <paramref name="read"/>, or only <paramref name="onlyWindowKey"/> and the others with an empty list.</summary>
    public sealed class FakeMoversQuery(MoversReadModel? read, string? onlyWindowKey = null) : IMoversQuery
    {
        public List<(string GameSlug, string WindowKey, MoversDirection Direction)> Calls { get; } = [];

        public Task<MoversReadModel?> GetAsync(string gameSlug, string windowKey, MoversDirection direction, CancellationToken cancellationToken)
        {
            Calls.Add((gameSlug, windowKey, direction));
            return Task.FromResult(onlyWindowKey is null || windowKey == onlyWindowKey ? read : Read(direction));
        }
    }

    private sealed class FakeResolver(IndexState state) : IPageIndexStateResolver
    {
        public Task<IndexState> ResolveAsync(string urlPath, CancellationToken cancellationToken) => Task.FromResult(state);
    }

    private sealed class FakeItemListNodeBuilder : IItemListNodeBuilder
    {
        public IReadOnlyList<JsonObject> Build(PageMetadata metadata, string listName, int totalItemCount, IReadOnlyList<ItemListEntry> shownEntries, int firstPosition = 1) =>
            [new JsonObject { ["@type"] = "ItemList", ["numberOfItems"] = totalItemCount }];
    }
}
