using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.ImportedHistory;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Headers;

namespace VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

/// <summary>
/// Maps the JSON series that <c>price-chart.js</c> fetches when a server-drawn chart is upgraded: items, cases and indexes,
/// free ranges only (7, 30 or 90 days), identical for every visitor, no cookie read or set. A missing entity, a page whose
/// index state is <c>Hidden</c> and any other <c>range</c> value are a 404.
/// </summary>
public sealed class ChartSeriesEndpointModule : IFeatureModule, IEndpointModule
{
    public const string ItemRoute = "/data/chart-series/{gameSlug:game}/items/{itemSlug}/{variantSlug}.json";
    public const string CaseRoute = "/data/chart-series/{gameSlug:game}/cases/{containerSlug}.json";
    public const string IndexRoute = "/data/chart-series/indexes/{indexSlug}.json";
    public const string ContentType = "application/json";

    private const int ReferencePriceSlot = 0;
    private const int ExpectedValueSlot = 1;

    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddChartSeriesEndpoint(configuration);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints
            .MapGet(ItemRoute, GetItemAsync)
            .CacheOutput(OutputCachePolicyNames.ItemPage)
            .WithDisplayName("Chart series: item");
        endpoints
            .MapGet(CaseRoute, GetCaseAsync)
            .CacheOutput(OutputCachePolicyNames.ItemPage)
            .WithDisplayName("Chart series: case");
        endpoints
            .MapGet(IndexRoute, GetIndexAsync)
            .CacheOutput(OutputCachePolicyNames.Index)
            .WithDisplayName("Chart series: index");
    }

    private static async Task<IResult> GetItemAsync(
        string gameSlug,
        string itemSlug,
        string variantSlug,
        HttpContext context,
        IVariantPageQuery variantPageQuery,
        IPriceHistoryQuery priceHistoryQuery,
        ImportedHistoryRules importedHistory,
        IOptions<ChartSeriesOptions> options,
        ICacheControlHeaderBuilder cacheControl,
        IStringLocalizer<ChartSeriesEndpointModule> localizer,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (!TryGetWindow(context, options.Value, timeProvider, out var window))
        {
            return Results.NotFound();
        }

        var page = await variantPageQuery.GetAsync(gameSlug, itemSlug, variantSlug, cancellationToken);
        if (page is null || page.IndexState == IndexState.Hidden)
        {
            return Results.NotFound();
        }

        var history = await priceHistoryQuery.GetAsync(
            page.Variant.Identifier,
            marketplaceIdentifier: null,
            window.FromUtc,
            window.ToUtc,
            PriceHistoryGranularity.Daily,
            cancellationToken);
        if (history is null)
        {
            return Results.NotFound();
        }

        var points = importedHistory.Shareable(page.Game.Slug, history.Points)
            .Select(point => new ChartSeriesPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Close))
            .ToList();
        var series = new[] { new ChartSeriesLine(localizer["ReferencePrice"].Value, ReferencePriceSlot, window.Clip(points)) };
        return Respond(context, cacheControl, OutputCachePolicyNames.ItemPage, series, CacheTags.Item(page.Item.Identifier), CacheTags.Prices(page.Game.Identifier));
    }

    private static async Task<IResult> GetCaseAsync(
        string gameSlug,
        string containerSlug,
        HttpContext context,
        IContainerPageQuery containerPageQuery,
        IOptions<ChartSeriesOptions> options,
        ICacheControlHeaderBuilder cacheControl,
        IStringLocalizer<ChartSeriesEndpointModule> localizer,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (!TryGetWindow(context, options.Value, timeProvider, out var window))
        {
            return Results.NotFound();
        }

        var page = await containerPageQuery.GetAsync(gameSlug, containerSlug, cancellationToken);
        if (page is null || page.IndexState == IndexState.Hidden)
        {
            return Results.NotFound();
        }

        var price = page.ValuationHistory.Select(point => new ChartSeriesPoint(point.Date, point.OpeningCost)).ToList();
        var expected = page.ValuationHistory.Select(point => new ChartSeriesPoint(point.Date, point.ExpectedValue)).ToList();
        var series = new[]
        {
            new ChartSeriesLine(localizer["CasePrice"].Value, ReferencePriceSlot, window.Clip(price)),
            new ChartSeriesLine(localizer["ExpectedValue"].Value, ExpectedValueSlot, window.Clip(expected)),
        };
        return Respond(context, cacheControl, OutputCachePolicyNames.ItemPage, series, CacheTags.Item(page.Container.ItemIdentifier), CacheTags.Prices(page.Game.Identifier));
    }

    private static async Task<IResult> GetIndexAsync(
        string indexSlug,
        HttpContext context,
        IIndexPageQuery indexPageQuery,
        IIndexValuesQuery indexValuesQuery,
        IOptions<ChartSeriesOptions> options,
        ICacheControlHeaderBuilder cacheControl,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (!TryGetWindow(context, options.Value, timeProvider, out var window))
        {
            return Results.NotFound();
        }

        var page = await indexPageQuery.GetAsync(indexSlug, cancellationToken);
        if (page is null || page.IndexState == IndexState.Hidden)
        {
            return Results.NotFound();
        }

        var values = await indexValuesQuery.GetAsync(page.Index.Identifier, window.FromUtc, window.ToUtc, IndexValueGranularity.Daily, cancellationToken);
        if (values is null)
        {
            return Results.NotFound();
        }

        var points = values.Values
            .Select(point => new ChartSeriesPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Value))
            .ToList();
        var series = new[] { new ChartSeriesLine(page.Index.Name, ReferencePriceSlot, window.Clip(points)) };
        return Respond(context, cacheControl, OutputCachePolicyNames.Index, series, CacheTags.Index(page.Index.Identifier));
    }

    private static bool TryGetWindow(HttpContext context, ChartSeriesOptions options, TimeProvider timeProvider, out ChartSeriesWindow window)
    {
        window = default;
        var values = context.Request.Query[ChartSeriesRange.QueryParameterName];
        if (values.Count > 1 || !ChartSeriesRange.TryGetDays(values.Count == 0 ? null : values[0], out var days))
        {
            return false;
        }

        window = ChartSeriesWindow.Create(timeProvider.GetUtcNow().UtcDateTime, Math.Min(days, options.MaximumDays));
        return true;
    }

    private static IResult Respond(
        HttpContext context,
        ICacheControlHeaderBuilder cacheControl,
        string policyName,
        IReadOnlyList<ChartSeriesLine> series,
        params string[] tags)
    {
        var cacheTags = context.Features.Get<IOutputCacheFeature>()?.Context.Tags;
        if (cacheTags is not null)
        {
            foreach (var tag in tags)
            {
                cacheTags.Add(tag);
            }
        }

        context.Response.Headers.CacheControl = cacheControl.Build(policyName);
        return Results.Bytes(ChartSeriesJsonWriter.Write(series), ContentType);
    }
}
