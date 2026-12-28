using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Indexes;
using VirtualEconomyIndex.Web.Pages.Items.Comparison;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Pages.Items.Analytics;

/// <summary>Finds what the price of an item is compared with: a gear set of its game, its best known items and the related ones.</summary>
public sealed class AnalyticsPartnerReader(
    IIndexListQuery indexListQuery,
    IIndexValuesQuery indexValuesQuery,
    IComparisonItemQuery comparisonItemQuery,
    IPriceHistoryQuery priceHistoryQuery,
    IndexTexts indexTexts,
    IOptions<GameHubOptions> hub,
    IOptions<ItemAnalyticsOptions> options)
{
    private const int FewestDays = 7;

    /// <summary>A set with fewer days is left out while the item itself has more.</summary>
    private const int LongEnoughDays = 30;

    /// <summary>The partners, one of them current, and the line of that one. Without a partner that has prices both are empty.</summary>
    public async Task<(IReadOnlyList<AnalyticsPartner> Partners, PartnerLine? Line)> ReadAsync(ItemPageContext context, PriceSeries series, string? asked, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(series);
        var item = context.Item;
        var memberships = item.IndexMemberships.Select(membership => membership.IndexSlug).ToHashSet(StringComparer.Ordinal);
        var set = (await indexListQuery.GetAsync(cancellationToken)).Indexes
            .Where(index => index.GameSlug == item.Game.Slug && index.Sparkline.Count >= Math.Clamp(series.LastIndex / 2, FewestDays, LongEnoughDays))
            .OrderByDescending(index => memberships.Contains(index.Slug))
            .FirstOrDefault();

        var known = hub.Value.KnownItemSlugs.TryGetValue(item.Game.Slug, out var slugs) ? slugs : [];
        List<string> wanted =
        [
            .. known.Concat(item.RelatedItems.Where(related => related.ReferencePrice is not null && ItemDrawing.RealPicture(related.ImageSourceUrl) is not null).Select(related => related.Slug))
                .Where(slug => slug != item.Item.Slug)
                .Distinct(StringComparer.Ordinal)
                .Take(options.Value.MostPartners * 2),
        ];

        // A partner reaches back at least half as far as the item, so that the comparison says something.
        var oldest = series.Days[^1].Date.AddDays(-Math.Max(FewestDays, series.LastIndex / 2));
        var items = (await comparisonItemQuery.GetWithHistoryAsync(item.Game.Identifier, wanted, oldest, cancellationToken))
            .Where(found => ItemDrawing.RealPicture(found.ImageSourceUrl) is not null)
            .Take(options.Value.MostPartners)
            .ToList();

        var page = ItemPageBodyBuilder.AnalyticsPath(context);
        string Address(string value) => page + (page.Contains('?', StringComparison.Ordinal) ? "&" : "?") + ItemPageContextFactory.CompareParameter + "=" + Uri.EscapeDataString(value) + "#comparison";

        var chosen = items.Find(found => found.Slug == asked);
        var isSet = chosen is null && set is not null;
        chosen ??= isSet ? null : items.FirstOrDefault();
        List<AnalyticsPartner> partners = [];
        if (set is not null)
        {
            var value = ItemComparisonSection.IndexPrefix + set.Slug;
            partners.Add(new AnalyticsPartner(value, indexTexts.Title(set.Slug, set.Name), Address(value), null, isSet));
        }

        partners.AddRange(items.Select(found => new AnalyticsPartner(found.Slug, GameHubItemReader.ShortName(found.Name), Address(found.Slug), found.ImageSourceUrl, found == chosen)));

        var from = series.Days[0].Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var to = series.Days[^1].Date.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        List<ChartPoint> points = [];
        if (isSet)
        {
            var values = await indexValuesQuery.GetAsync(set!.Identifier, from, to, IndexValueGranularity.Daily, cancellationToken);
            points = [.. (values?.Values ?? []).Select(value => new ChartPoint(DateOnly.FromDateTime(value.PeriodStartUtc), value.Value))];
        }
        else if (chosen is not null)
        {
            var history = await priceHistoryQuery.GetAsync(chosen.VariantIdentifier, null, from, to, PriceHistoryGranularity.Daily, cancellationToken);
            points = [.. (history?.Points ?? []).Select(point => new ChartPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Close))];
        }

        return points.Count < FewestDays || points[0].Value <= 0m
            ? ([], null)
            : (partners, new PartnerLine(isSet ? indexTexts.Title(set!.Slug, set.Name) : GameHubItemReader.ShortName(chosen!.Name), PriceSeries.From(points, []).Days));
    }
}
