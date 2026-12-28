using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.Items.Analytics;

/// <summary>
/// Every chart of one item, <c>/{game}/items/{item}/analytics/</c> and the same behind the address of a version. It opens from the button on
/// the item page and closes back to it. Search engines get the item page, which holds the same prices.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemPage)]
public sealed class ItemAnalyticsModel(
    ItemPageContextFactory contextFactory,
    IPriceHistoryQuery priceHistoryQuery,
    AnalyticsPartnerReader partnerReader,
    ItemAnalyticsBuilder builder,
    ShareCardLinks shareCardLinks,
    IStringLocalizer<ItemAnalyticsModel> text,
    IOptions<ItemAnalyticsOptions> options,
    TimeProvider timeProvider) : PublicPageModel
{
    /// <summary>The parameter that chooses lines or candles.</summary>
    public const string KindParameter = "kind";

    public ItemAnalytics Analytics { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(
        string gameSlug,
        string itemSlug,
        string? variantSlug,
        string? range,
        CancellationToken cancellationToken,
        [FromQuery(Name = KindParameter)] string? kind = null,
        [FromQuery(Name = ItemPageContextFactory.CompareParameter)] string? compare = null,
        [FromQuery(Name = ItemPageContextFactory.VariantParameter)] string? variant = null)
    {
        if (!ItemPageContextFactory.TryParseItemRange(range, out var chartRange) || kind is not (null or "candles"))
        {
            return NotFound();
        }

        var context = await contextFactory.CreateAsync(gameSlug, itemSlug, ChartRange.OneYear, cancellationToken, variantSlug ?? variant);
        if (context?.SelectedVariant is not { } shown)
        {
            return NotFound();
        }

        // The version has a page of its own only where that page is served; the address of this page follows it.
        context = context with { IsVariantPage = variantSlug is not null && shown.IsPageServed };
        var window = ChartSeriesWindow.Create(timeProvider.GetUtcNow().UtcDateTime, options.Value.MaximumDays);
        var history = await priceHistoryQuery.GetAsync(shown.Identifier, null, window.FromUtc, window.ToUtc, PriceHistoryGranularity.Daily, cancellationToken);
        IReadOnlyList<ChartPoint> points =
        [
            .. (history?.Points ?? [])
                .Where(point => point.Close > 0m)
                .Select(point => new ChartPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Close, point.IsCarriedForward, point.IsImported)),
        ];
        if (shown.LowestPrice is not null)
        {
            points = IndexPageBodyBuilder.EndAtCurrentValue(points, shown.ReferencePrice?.Amount, shown.ReferencePrice?.ObservedAtUtc);
        }

        // An item without days yet still has its marketplaces and versions to compare.
        if (points.Count == 0 && shown.ReferencePrice is { } price)
        {
            points = [new ChartPoint(DateOnly.FromDateTime(price.ObservedAtUtc), price.Amount)];
        }

        if (points.Count == 0 || points[^1].Value <= 0m)
        {
            return NotFound();
        }

        // The game first: its currency decides how every price on the page is written.
        this.SetPageType(WebPageTypes.Item);
        this.SetGame(context.Item.Game.Slug, context.Item.Game.Identifier);
        var series = PriceSeries.From(points, options.Value.UnreadDays);
        var (partners, line) = await partnerReader.ReadAsync(context, series, compare, cancellationToken);
        int? days = range is null ? null : chartRange switch
        {
            ChartRange.ThirtyDays => 30,
            ChartRange.NinetyDays => 90,
            _ => null,
        };
        Analytics = builder.Build(context, series, new AnalyticsChoice(days, kind is not null), partners, line);
        if (Analytics.Panels.Count == 0)
        {
            return NotFound();
        }

        var item = context.Item;
        Metadata.Title = text["Title", Analytics.Name, item.Game.ShortName].Value;
        Metadata.Description = text["Description", Analytics.Name, Analytics.Panels[0].Heading].Value;
        Metadata.CanonicalPath = ItemPageBodyBuilder.AnalyticsPath(context).Split('?')[0];
        Metadata.IndexState = IndexState.NoIndex;
        Metadata.CacheTags.Add(CacheTags.Item(item.Item.Identifier));
        Metadata.CacheTags.Add(CacheTags.Prices(item.Game.Identifier));
        Metadata.OpenGraph.ImageAlternativeText = Analytics.Name;
        if (shown.ReferencePrice is not null)
        {
            Metadata.OpenGraph.ImagePath = shown.Identifier == item.DefaultVariantIdentifier
                ? shareCardLinks.ForItem(item.Game.Slug, item.Item.Slug)
                : shown.IsPageServed ? shareCardLinks.ForVariant(item.Game.Slug, item.Item.Slug, shown.Slug) : Metadata.OpenGraph.ImagePath;
        }

        return Page();
    }
}
