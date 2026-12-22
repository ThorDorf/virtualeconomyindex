using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Features.Content.ChartShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using InlineFakes = VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.ChartShortCodes;

public sealed class ChartShortCodeResolverTests
{
    private const int FreeDays = 90;

    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    [Theory]
    [InlineData("30-days", 31)]
    [InlineData("90-days", 91)]
    [InlineData("1-year", 91)]
    [InlineData("all", 91)]
    public async Task An_item_chart_never_holds_more_than_the_free_history(string range, int expectedPoints)
    {
        var model = await ResolveModelAsync(["item", "ak-47-redline", range]);

        Assert.Equal(expectedPoints, model.Series.Count);
        Assert.All(model.Series, point => Assert.True(point.Date >= Today.AddDays(-FreeDays)));
        Assert.Equal(ChartUnit.Currency, model.Unit);
        Assert.Equal([ChartRange.OneYear, ChartRange.All], model.LockedRanges);
        Assert.StartsWith("/data/chart-series/cs2/items/ak-47-redline/field-tested.json", model.SeriesUrl, StringComparison.Ordinal);
        Assert.Equal(range is "1-year" or "all", model.Summary.Contains("the last 90 days.", StringComparison.Ordinal) && model.Summary.Contains("The chart shows", StringComparison.Ordinal));
        Assert.Contains("Last observation 19 Dec 2026", model.SourceNote, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_case_chart_is_the_price_history_of_the_case()
    {
        var model = await ResolveModelAsync(["case", "kilowatt-case", "all"]);

        Assert.Equal("Kilowatt Case", model.Title);
        Assert.Equal(FreeDays + 1, model.Series.Count);
        Assert.Null(model.SeriesUrl);
    }

    [Theory]
    [InlineData("90-days", 91, true)]
    [InlineData("1-year", 366, false)]
    [InlineData("all", 500, false)]
    public async Task An_index_chart_honours_every_range(string range, int expectedPoints, bool hasSeriesAddress)
    {
        var model = await ResolveModelAsync(["index", "cs2-100", range], new FakeIndexValuesQuery(pointCount: 500));

        Assert.Equal(expectedPoints, model.Series.Count);
        Assert.Equal(ChartUnit.IndexPoints, model.Unit);
        Assert.Empty(model.LockedRanges);
        Assert.Equal(hasSeriesAddress ? "/data/chart-series/indexes/cs2-100.json?range=90-days" : null, model.SeriesUrl);
        Assert.Equal("/indexes/cs2-100/#constituents", model.Index!.ConstituentsUrl);
        Assert.Contains("1 Jan 2025", model.Index.BaseStatement, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_market_capitalisation_chart_shows_the_listed_value()
    {
        var block = await ResolveBlockAsync(["market-capitalisation", "cs2", "1-year"]);
        var model = block.Select(null);

        Assert.Contains("<figure", await RenderAsync(block), StringComparison.Ordinal);
        Assert.Equal([100m, 200m], model.Series.Select(point => point.Value));
        Assert.Equal(ChartRange.OneYear, model.Range);
        Assert.Null(model.SeriesUrl);
        Assert.Null(model.Index);
    }

    [Theory]
    [InlineData("item", "?range=30-days", "30 days")]
    [InlineData("item", "?range=7-days", "7 days")]
    [InlineData("item", "?range=1-year", "90 days")]
    [InlineData("item", "?range=nonsense", "90 days")]
    [InlineData("item", "", "90 days")]
    [InlineData("index", "?range=1-year", "1 year")]
    public async Task The_page_shows_the_range_of_its_address_unless_that_is_locked(string kind, string query, string expected)
    {
        var block = await ResolveBlockAsync([kind, kind == "item" ? "ak-47-redline" : "cs2-100", "90-days"], new FakeIndexValuesQuery(pointCount: 500));

        using var document = new HtmlParser().ParseDocument(await RenderAsync(block, query));

        Assert.Equal(expected, document.QuerySelector("[aria-current='true']")!.TextContent);
    }

    [Theory]
    [InlineData("item", "no-such-item", "90-days")]
    [InlineData("case", "no-such-case", "90-days")]
    [InlineData("index", "no-such-index", "90-days")]
    [InlineData("market-capitalisation", "no-such-game", "90-days")]
    [InlineData("item", "ak-47-redline", "2-days")]
    [InlineData("item", "ak-47-redline")]
    [InlineData("weather", "ak-47-redline", "90-days")]
    public async Task An_unknown_slug_kind_or_range_gives_no_chart(params string[] arguments) => Assert.Null(await ResolveAsync(arguments));

    [Fact]
    public async Task The_default_variant_is_shown_and_named() =>
        Assert.Equal("AK-47 | Redline (field-tested)", (await ResolveModelAsync(["item", "ak-47-redline", "90-days"])).Title);

    [Fact]
    public async Task A_hidden_index_page_is_not_linked()
    {
        var block = await ResolveBlockAsync(["index", "cs2-100", "90-days"], indexState: IndexState.Hidden);

        var html = await RenderAsync(block);
        Assert.DoesNotContain("/indexes/", html, StringComparison.Ordinal);
        Assert.Contains("<figure", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task History_shorter_than_the_range_is_not_called_by_the_range()
    {
        var model = await ResolveModelAsync(["index", "cs2-100", "1-year"], new FakeIndexValuesQuery(pointCount: 40));

        Assert.Contains("over the full history", model.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Fewer_than_two_points_render_the_empty_state()
    {
        var block = await ResolveBlockAsync(["index", "cs2-100", "90-days"], new FakeIndexValuesQuery(pointCount: 1));

        Assert.All(block.Charts, chart => Assert.Empty(chart.Summary));
        Assert.Contains("data-state=\"empty\"", await RenderAsync(block), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("item", "ak-47-redline")]
    [InlineData("index", "cs2-100")]
    public async Task The_block_is_one_figure_with_a_data_table_and_no_script_or_inline_style(string kind, string slug)
    {
        using var document = new HtmlParser().ParseDocument(await RenderAsync(await ResolveBlockAsync([kind, slug, "90-days"])));

        var figure = Assert.Single(document.QuerySelectorAll("figure"));
        Assert.NotEmpty(figure.QuerySelectorAll("table tbody tr"));
        Assert.Empty(document.QuerySelectorAll("script, [style]"));
        Assert.Contains("Last observation", document.QuerySelector("p > small")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void The_host_has_exactly_one_resolver_for_charts()
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var invocation = new ShortCodeInvocation("chart", ["item", "ak-47-redline", "90-days"], IsBlock: true);

        Assert.Single(scope.ServiceProvider.GetServices<IShortCodeResolver>(), resolver => resolver.CanResolve(invocation));
    }

    private static async Task<ChartBlockViewModel> ResolveBlockAsync(string[] arguments, FakeIndexValuesQuery? indexValues = null, IndexState indexState = IndexState.Indexable) =>
        Assert.IsType<ChartBlockViewModel>(Assert.IsType<BlockShortCodeResult>(await ResolveAsync(arguments, indexValues, indexState)).Model);

    /// <summary>The chart shown when the address names no range.</summary>
    private static async Task<ChartBlockChart> ResolveModelAsync(string[] arguments, FakeIndexValuesQuery? indexValues = null, IndexState indexState = IndexState.Indexable) =>
        (await ResolveBlockAsync(arguments, indexValues, indexState)).Select(null);

    private static async Task<ShortCodeResult?> ResolveAsync(string[] arguments, FakeIndexValuesQuery? indexValues = null, IndexState indexState = IndexState.Indexable)
    {
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
            .BuildServiceProvider();
        var resolver = new ChartShortCodeResolver(
            new FakeItems(),
            new InlineFakes.FakeContainerPageQuery(ContainerPage(null)),
            new InlineFakes.FakeVariantPageQuery(VariantPage(null)),
            new FakePriceHistory(),
            new InlineFakes.FakeIndexPageQuery(IndexPage() with { IndexState = indexState }),
            indexValues ?? new FakeIndexValuesQuery(),
            new InlineFakes.FakeGameHubQuery(HubSamples.Hub()),
            new FakeCapitalisation(),
            new ChartSummaryBuilder(provider.GetRequiredService<IStringLocalizer<ChartSummaryBuilder>>()),
            Formatter,
            provider.GetRequiredService<IStringLocalizer<ChartShortCodesModule>>(),
            Microsoft.Extensions.Options.Options.Create(new ChartSeriesOptions { MaximumDays = FreeDays }),
            Options(),
            Microsoft.Extensions.Options.Options.Create(new IndexPageOptions()),
            Clock);
        return await resolver.ResolveAsync(new ShortCodeInvocation("chart", arguments, IsBlock: true), GameContext, CancellationToken.None);
    }

    private static async Task<string> RenderAsync(ChartBlockViewModel model, string query = "")
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var actionContext = new ActionContext(new DefaultHttpContext { RequestServices = services }, new RouteData(), new ActionDescriptor());
        actionContext.HttpContext.Request.QueryString = new QueryString(query);
        var view = services.GetRequiredService<IRazorViewEngine>()
            .GetView(null, "~/Pages/EditorialBlocks/Charts/_ChartBlock.cshtml", isMainPage: false).EnsureSuccessful([]).View!;
        var viewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = model };
        var temporaryData = services.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(actionContext.HttpContext);
        await using var writer = new StringWriter();
        await view.RenderAsync(new ViewContext(actionContext, view, viewData, temporaryData, writer, new HtmlHelperOptions()));
        return writer.ToString();
    }

    /// <summary>The Redline and the Kilowatt Case, each with one variant.</summary>
    private sealed class FakeItems : IItemPageQuery
    {
        public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken) =>
            Task.FromResult(itemSlug is "ak-47-redline" or "kilowatt-case" ? ItemPage(Variant(6, "well-worn", Price(9m)), Variant(7, "field-tested", Price(20m))) with { DefaultVariantIdentifier = 7 } : null);
    }

    /// <summary>Two closes after a first one without a priced variant; hourly rows are never wanted, because a chart has one point a day.</summary>
    private sealed class FakeCapitalisation : IMarketCapitalisationQuery
    {
        public Task<MarketCapitalisationReadModel?> GetAsync(
            CapitalisationScopeType scopeType, int scopeIdentifier, DateTime fromUtc, DateTime toUtc, bool dailyClosesOnly, CancellationToken cancellationToken)
        {
            Assert.True(dailyClosesOnly);
            return Task.FromResult<MarketCapitalisationReadModel?>(new MarketCapitalisationReadModel(
                scopeType,
                scopeIdentifier,
                [
                    new(Now.UtcDateTime.AddDays(-2), true, 0m, null, 5, 0),
                    new(Now.UtcDateTime.AddDays(-1), true, 100m, null, 5, 5),
                    new(Now.UtcDateTime, true, 200m, null, 5, 5),
                ]));
        }
    }

    /// <summary>A close for each of the last 400 days, whatever window is asked for.</summary>
    private sealed class FakePriceHistory : IPriceHistoryQuery
    {
        public Task<PriceHistoryReadModel?> GetAsync(
            int variantIdentifier, short? marketplaceIdentifier, DateTime fromUtc, DateTime toUtc, PriceHistoryGranularity granularity, CancellationToken cancellationToken) =>
            Task.FromResult<PriceHistoryReadModel?>(new PriceHistoryReadModel(variantIdentifier, null, granularity, [.. Enumerable.Range(0, 400).Reverse().Select(age =>
                new PriceHistoryPointReadModel(Now.UtcDateTime.Date.AddDays(-age), 10m, 10m, 10m, 10m + (age % 7), null, false))]));
    }
}
