using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ImportedHistory;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>Fills a frame from the same read models as the page it links to, so both show the same figures (tasks API-032 and API-033).</summary>
public sealed class EmbedChartFactory(
    IItemPageQuery itemPageQuery,
    IContainerPageQuery containerPageQuery,
    IIndexPageQuery indexPageQuery,
    IPriceHistoryQuery priceHistoryQuery,
    IndexChartDataFactory indexChartDataFactory,
    IndexPageBodyBuilder indexPageBodyBuilder,
    IItemPictureColour pictureColour,
    ImportedHistoryRules importedHistory,
    IDisplayFormatter formatter,
    IStringLocalizer<EmbedModule> text,
    TimeProvider timeProvider)
{
    /// <summary>The chart of an item. A case has its own page and is found under the same slug. Null when no page is served or no price is known.</summary>
    public async Task<EmbedChart?> ForItemAsync(string gameSlug, string itemSlug, EmbedParameters parameters, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var page = await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken);
        if (page is null || page.IndexState == IndexState.Hidden)
        {
            return await ForCaseAsync(gameSlug, itemSlug, parameters.Range, cancellationToken);
        }

        var variant = page.Variants.FirstOrDefault(candidate => candidate.Slug == parameters.VariantSlug)
            ?? page.Variants.FirstOrDefault(candidate => candidate.Identifier == page.DefaultVariantIdentifier)
            ?? (page.Variants.Count > 0 ? page.Variants[0] : null);
        return variant?.ReferencePrice is not { } price
            ? null
            : await CreateAsync(
                page.Game.Slug,
                page.Item.Name,
                page.Variants.Count > 1 ? variant.Label : null,
                variant.Identifier,
                price,
                variant.LowestPrice is not null,
                pictureColour.GetHueStep(page.Item.ImageSourceUrl, page.Game.Slug),
                ItemPageBodyBuilder.ItemPath(page.Game.Slug, page.Item.Slug),
                [CacheTags.Item(page.Item.Identifier), CacheTags.Prices(page.Game.Identifier)],
                parameters.Range,
                cancellationToken);
    }

    /// <summary>The chart of an index, or null when it has no served page or no value.</summary>
    public async Task<EmbedChart?> ForIndexAsync(string indexSlug, EmbedParameters parameters, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var page = await indexPageQuery.GetAsync(indexSlug, cancellationToken);
        if (page is null || page.IndexState == IndexState.Hidden || page.Index is not { CurrentValue: { } value, CurrentValueAtUtc: { } valueAtUtc } index)
        {
            return null;
        }

        var chart = await indexChartDataFactory.CreateAsync(index.Identifier, index.Slug, index.Name, parameters.Range, indexPageBodyBuilder.UnitOf(index.Slug), cancellationToken);
        return new EmbedChart(
            index.Name,
            null,
            indexPageBodyBuilder.FormatValue(index.Slug, value),
            text["IndexNote", FormatMoment(valueAtUtc)].Value,
            IndexPageBodyBuilder.EndAtCurrentValue(chart.Points, value, valueAtUtc),
            amount => indexPageBodyBuilder.FormatValue(index.Slug, amount),
            indexPageBodyBuilder.StageHue(index.Slug),
            IndexPageBodyBuilder.IndexPath(index.Slug),
            [CacheTags.Index(index.Identifier)],
            OutputCachePolicyNames.Index);
    }

    private async Task<EmbedChart?> ForCaseAsync(string gameSlug, string containerSlug, ChartRange range, CancellationToken cancellationToken)
    {
        var page = await containerPageQuery.GetAsync(gameSlug, containerSlug, cancellationToken);
        return page is null || page.IndexState == IndexState.Hidden || page.ReferencePrice is not { } price || page.DefaultVariant is not { } variant
            ? null
            : await CreateAsync(
                page.Game.Slug,
                page.Container.Name,
                null,
                variant.Identifier,
                price,
                isCurrent: true,
                pictureColour.GetHueStep(page.Container.ImageSourceUrl, page.Game.Slug),
                EmbedLinks.CasePath(page.Game.Slug, containerSlug),
                [CacheTags.Item(page.Container.ItemIdentifier), CacheTags.Prices(page.Game.Identifier)],
                range,
                cancellationToken);
    }

    private async Task<EmbedChart> CreateAsync(
        string gameSlug,
        string name,
        string? detail,
        int variantIdentifier,
        PriceReadModel price,
        bool isCurrent,
        int? hueStep,
        string pagePath,
        IReadOnlyList<string> cacheTags,
        ChartRange range,
        CancellationToken cancellationToken)
    {
        ChartSeriesRange.TryGetDays(ChartRangeLinks.Value(range), out var days);
        var window = ChartSeriesWindow.Create(timeProvider.GetUtcNow().UtcDateTime, days);
        var history = await priceHistoryQuery.GetAsync(variantIdentifier, null, window.FromUtc, window.ToUtc, PriceHistoryGranularity.Daily, cancellationToken);
        var points = importedHistory.Shareable(gameSlug, history?.Points)
            .Select(point => new ChartPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Close))
            .Where(point => point.Date >= window.FirstDay)
            .OrderBy(point => point.Date)
            .ToList();
        return new EmbedChart(
            name,
            detail,
            formatter.FormatPrice(price.Amount),
            text[isCurrent ? "PriceNote" : "LastPriceNote", FormatMoment(price.ObservedAtUtc)].Value,
            isCurrent ? IndexPageBodyBuilder.EndAtCurrentValue(points, price.Amount, price.ObservedAtUtc) : points,
            amount => formatter.FormatPrice(amount),
            hueStep,
            pagePath,
            cacheTags,
            OutputCachePolicyNames.ItemPage);
    }

    private string FormatMoment(DateTime atUtc) => formatter.FormatDateTime(new DateTimeOffset(DateTime.SpecifyKind(atUtc, DateTimeKind.Utc)));
}
