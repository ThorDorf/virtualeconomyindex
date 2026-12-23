using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>
/// Cached as long as the lists that show the same prices. The case, index and marketplace figures come from the read models of the pages that show the same numbers, so a statistics
/// page never disagrees with the page it links to. Only the figures over all skins have statements of their own.
/// </summary>
internal sealed class StatisticsQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    IContainerListQuery containerListQuery,
    IIndexListQuery indexListQuery,
    IMarketplaceListQuery marketplaceListQuery,
    IOptions<StatisticsOptions> options) : IStatisticsQuery
{
    private const string CacheKeyPrefix = "Statistics";
    private const int ContainerPageSize = 500;

    /// <summary>An item has at most ten versions (five wears, with and without StatTrak), so this many prices always hold enough items.</summary>
    private const int MaximumVariantsPerItem = 10;

    private static readonly string[] CacheTagNames = [CacheTags.Content, CacheTags.PricesAll];

    public Task<StatisticsReadModel?> GetAsync(string topicSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(topicSlug);

        Func<CancellationToken, Task<StatisticsReadModel?>>? read = topicSlug switch
        {
            StatisticsTopics.CasePrices => ReadCasePricesAsync,
            StatisticsTopics.MostExpensiveSkins => ReadMostExpensiveSkinsAsync,
            StatisticsTopics.MarketplaceFees => ReadMarketplaceFeesAsync,
            StatisticsTopics.SkinPriceTrends => ReadSkinPriceTrendsAsync,
            _ => null,
        };

        return read is null
            ? Task.FromResult<StatisticsReadModel?>(null)
            : cachedQuery.GetOrCreateAsync($"{CacheKeyPrefix}:{topicSlug}", QueryCachePolicyNames.ItemList, CacheTagNames, read, cancellationToken);
    }

    public async Task<IReadOnlyList<StatisticsExpensiveItemReadModel>> GetMostExpensiveSkinsAsync(int count, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        return await cachedQuery.GetOrCreateAsync<IReadOnlyList<StatisticsExpensiveItemReadModel>>(
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:MostExpensiveSkins:{count}"),
            QueryCachePolicyNames.ItemList,
            CacheTagNames,
            async token => await ReadExpensiveItemsAsync(count, token),
            cancellationToken) ?? [];
    }

    private async Task<StatisticsReadModel?> ReadCasePricesAsync(CancellationToken cancellationToken)
    {
        var list = await containerListQuery.GetAsync(
            StatisticsTopics.GameSlug, ContainerType.Case, ContainerListSort.PriceDescending, new PagedRequest(1, ContainerPageSize), cancellationToken);
        var closes = await ReadIndexClosesAsync(StatisticsTopics.CaseIndexSlug, cancellationToken);

        var priced = (list?.Containers ?? []).Where(container => container.ReferencePrice is not null).ToList();
        var dearest = priced.Count == 0 ? null : priced[0];
        var cheapest = priced.Count == 0 ? null : priced[^1];
        var changes = priced.Where(container => container.ChangePercent30Days is not null).Select(container => container.ChangePercent30Days!.Value).ToList();

        // The stored return ratio is value divided by cost; what a reader calls the return is that as a percentage of the cost.
        var returnRatios = priced.Where(container => container.ReturnRatio is not null).Select(container => container.ReturnRatio!.Value).ToList();
        var figures = new FigureList(StatisticsTopics.CasePrices, priced.Max(container => container.ReferencePrice?.ObservedAtUtc));
        figures.Add("cases-tracked", priced.Count == 0 ? null : priced.Count, StatisticsFigureUnit.Count);
        figures.Add("median-case-price", Median(priced.Select(container => container.ReferencePrice!.Amount)), StatisticsFigureUnit.Money);
        figures.Add("cheapest-case-price", cheapest?.ReferencePrice?.Amount, StatisticsFigureUnit.Money);
        figures.AddText("cheapest-case-name", cheapest?.ItemName);
        figures.Add("most-expensive-case-price", dearest?.ReferencePrice?.Amount, StatisticsFigureUnit.Money);
        figures.AddText("most-expensive-case-name", dearest?.ItemName);
        figures.Add("cases-up-30-days", changes.Count == 0 ? null : changes.Count(change => change > 0m), StatisticsFigureUnit.Count);
        figures.Add("cases-unchanged-30-days", changes.Count == 0 ? null : changes.Count(change => change == 0m), StatisticsFigureUnit.Count);
        figures.Add("cases-down-30-days", changes.Count == 0 ? null : changes.Count(change => change < 0m), StatisticsFigureUnit.Count);
        figures.Add("median-change-30-days", Median(changes), StatisticsFigureUnit.ChangePercent);
        figures.Add("cases-valued", returnRatios.Count == 0 ? null : returnRatios.Count, StatisticsFigureUnit.Count);
        figures.Add("median-return-ratio", Median(returnRatios) * 100m, StatisticsFigureUnit.Percent);
        AddIndexClose(figures, "case-index-value", closes);
        return figures.ToReadModel();
    }

    private async Task<StatisticsReadModel?> ReadMostExpensiveSkinsAsync(CancellationToken cancellationToken)
    {
        var items = await ReadExpensiveItemsAsync(1, cancellationToken);
        var top = items.Count == 0 ? null : items[0];

        var figures = new FigureList(StatisticsTopics.MostExpensiveSkins, top?.Price.ObservedAtUtc);
        figures.Add("top-price", top?.Price.Amount, StatisticsFigureUnit.Money);
        figures.AddText("top-item-name", top?.ItemName);
        figures.AddText("top-item-version", VariantLabels.Shown(top?.VariantLabel));
        foreach (var limit in (int[])[100, 1000, 10000])
        {
            int? above = top is null
                ? null
                : await PricedSkins()
                    .Where(row => row.Price.Price >= limit)
                    .Select(row => row.Variant.ItemIdentifier)
                    .Distinct()
                    .CountAsync(cancellationToken);
            figures.Add(string.Create(CultureInfo.InvariantCulture, $"items-above-{limit}"), above, StatisticsFigureUnit.Count);
        }

        return figures.ToReadModel();
    }

    private async Task<StatisticsReadModel?> ReadMarketplaceFeesAsync(CancellationToken cancellationToken)
    {
        var marketplaces = (await marketplaceListQuery.GetAsync(cancellationToken)).Marketplaces;
        var confirmed = marketplaces
            .Where(marketplace => marketplace.Fees.IsConfirmed && (marketplace.Fees.Schedule.SellerFeePercent is not null || marketplace.Fees.Notes.Seller is not null))
            .ToList();

        // A fee that varies is confirmed, but has no single number to compare.
        var fixedFees = confirmed
            .Where(marketplace => marketplace.Fees.Schedule.SellerFeePercent is not null && marketplace.Fees.Notes.Seller is null)
            .Select(marketplace => (marketplace.Name, Fee: marketplace.Fees.Schedule.SellerFeePercent!.Value))
            .ToList();
        if (fixedFees.Count < options.Value.MinimumFixedFeeCount)
        {
            fixedFees.Clear();
        }

        decimal? lowest = fixedFees.Count == 0 ? null : fixedFees.Min(marketplace => marketplace.Fee);
        decimal? highest = fixedFees.Count == 0 ? null : fixedFees.Max(marketplace => marketplace.Fee);

        var figures = new FigureList(StatisticsTopics.MarketplaceFees, confirmed.Max(marketplace => marketplace.Fees.VerifiedOn)?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        figures.Add("marketplaces-tracked", marketplaces.Count == 0 ? null : marketplaces.Count, StatisticsFigureUnit.Count);
        figures.Add("fees-confirmed", confirmed.Count == 0 ? null : confirmed.Count, StatisticsFigureUnit.Count);
        figures.Add("fixed-fees", fixedFees.Count == 0 ? null : fixedFees.Count, StatisticsFigureUnit.Count);
        figures.Add("lowest-seller-fee", lowest, StatisticsFigureUnit.Percent);
        figures.AddText("lowest-seller-fee-marketplaces", NamesOf(lowest));
        figures.Add("highest-seller-fee", highest, StatisticsFigureUnit.Percent);
        figures.AddText("highest-seller-fee-marketplaces", NamesOf(highest));
        figures.Add("median-seller-fee", Median(fixedFees.Select(marketplace => marketplace.Fee)), StatisticsFigureUnit.Percent);
        return figures.ToReadModel();

        string? NamesOf(decimal? fee)
        {
            var names = fixedFees.Where(marketplace => marketplace.Fee == fee).Select(marketplace => marketplace.Name).ToList();
            return names.Count switch
            {
                0 => null,
                1 => names[0],
                var count when count > options.Value.MaximumNamedMarketplaces => null,
                _ => string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1],
            };
        }
    }

    private async Task<StatisticsReadModel?> ReadSkinPriceTrendsAsync(CancellationToken cancellationToken)
    {
        var closes = await ReadIndexClosesAsync(StatisticsTopics.SkinIndexSlug, cancellationToken);
        var changes = await PricedSkins()
            .Where(row => row.Price.ChangePercent30Days != null)
            .GroupBy(row => 1)
            .Select(group => new
            {
                Total = group.Count(),
                Up = group.Count(row => row.Price.ChangePercent30Days > 0m),
                Down = group.Count(row => row.Price.ChangePercent30Days < 0m),
                CalculatedAtUtc = group.Max(row => row.Price.CalculatedAtUtc),
            })
            .FirstOrDefaultAsync(cancellationToken);

        var figures = new FigureList(StatisticsTopics.SkinPriceTrends, changes?.CalculatedAtUtc);
        AddIndexClose(figures, "cs2-100-value", closes);
        AddIndexChange(figures, "cs2-100-change-7-days", closes, 7);
        AddIndexChange(figures, "cs2-100-change-30-days", closes, 30);
        figures.Add("versions-compared", changes?.Total, StatisticsFigureUnit.Count);
        figures.Add("gainers-share-30-days", Share(changes?.Up, changes?.Total), StatisticsFigureUnit.Percent);
        figures.Add("unchanged-share-30-days", Share(changes?.Total - changes?.Up - changes?.Down, changes?.Total), StatisticsFigureUnit.Percent);
        figures.Add("losers-share-30-days", Share(changes?.Down, changes?.Total), StatisticsFigureUnit.Percent);
        return figures.ToReadModel();
    }

    private async Task<List<StatisticsExpensiveItemReadModel>> ReadExpensiveItemsAsync(int count, CancellationToken cancellationToken)
    {
        var rows = await PricedSkins()
            .OrderByDescending(row => row.Price.Price)
            .ThenBy(row => row.Variant.Identifier)
            .Take(count * MaximumVariantsPerItem)
            .Select(row => new
            {
                row.Variant.ItemIdentifier,
                row.Variant.Item!.Name,
                row.Variant.Item.Slug,
                row.Variant.Label,
                row.Variant.Item.ImageSourceUrl,
                Amount = row.Price.Price!.Value,
                row.Price.CalculatedAtUtc,
                row.Price.MarketplaceCount,
            })
            .ToListAsync(cancellationToken);

        return
        [
            .. rows.DistinctBy(row => row.ItemIdentifier).Take(count).Select(row => new StatisticsExpensiveItemReadModel(
                row.Name,
                row.Slug,
                row.Label,
                row.ImageSourceUrl,
                new PriceReadModel(row.Amount, CurrencyCode.UnitedStatesDollar.Value, null, null, DateTime.SpecifyKind(row.CalculatedAtUtc, DateTimeKind.Utc)),
                row.MarketplaceCount)),
        ];
    }

    /// <summary>The versions of weapon skins, knives and gloves with a price from enough marketplaces.</summary>
    private IQueryable<PricedVariant> PricedSkins()
    {
        var minimumMarketplaceCount = options.Value.MinimumMarketplaceCount;
        return from price in context.Set<ReferencePrice>().AsNoTracking()
               join variant in context.Set<ItemVariant>().AsNoTracking() on price.VariantIdentifier equals variant.Identifier
               where price.Price != null
                   && price.MarketplaceCount >= minimumMarketplaceCount
                   && variant.Item!.Game!.Slug == StatisticsTopics.GameSlug
                   && StatisticsTopics.SkinClassKeys.Contains(variant.Item.ItemClass!.ClassKey)
               select new PricedVariant { Price = price, Variant = variant };
    }

    /// <summary>The final daily closes of the last 90 days, oldest first; empty while the index is not live.</summary>
    private async Task<IReadOnlyList<SparklinePointReadModel>> ReadIndexClosesAsync(string indexSlug, CancellationToken cancellationToken) =>
        (await indexListQuery.GetAsync(cancellationToken)).Indexes.FirstOrDefault(index => index.Slug == indexSlug)?.Sparkline ?? [];

    /// <summary>The last daily close: the value that never changes afterwards, so the one to quote.</summary>
    private static void AddIndexClose(FigureList figures, string name, IReadOnlyList<SparklinePointReadModel> closes)
    {
        var last = closes.Count == 0 ? null : closes[^1];
        figures.Add(name, last?.Value, StatisticsFigureUnit.IndexValue, last?.Date.ToDateTime(TimeOnly.MinValue));
    }

    /// <summary>From close to close, so that a reader can check it in the table of daily closes.</summary>
    private static void AddIndexChange(FigureList figures, string name, IReadOnlyList<SparklinePointReadModel> closes, int days)
    {
        var last = closes.Count == 0 ? null : closes[^1];
        var earlier = last is null ? null : closes.FirstOrDefault(close => close.Date == last.Date.AddDays(-days));
        decimal? change = last is null || earlier is null || earlier.Value == 0m ? null : 100m * (last.Value - earlier.Value) / earlier.Value;
        figures.Add(name, change, StatisticsFigureUnit.ChangePercent, last?.Date.ToDateTime(TimeOnly.MinValue));
    }

    private static decimal? Share(int? part, int? total) => part is { } some && total is > 0 and { } all ? 100m * some / all : null;

    private static decimal? Median(IEnumerable<decimal> values)
    {
        var sorted = values.Order().ToList();
        return sorted.Count == 0 ? null : (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2m;
    }

    private sealed class PricedVariant
    {
        public required ReferencePrice Price { get; init; }

        public required ItemVariant Variant { get; init; }
    }

    private sealed class FigureList(string topicSlug, DateTime? observedAtUtc)
    {
        private readonly List<StatisticsFigureReadModel> figures =
        [
            new(topicSlug + ".as-of", null, null, StatisticsFigureUnit.Date, AsUtc(observedAtUtc)),
        ];

        public void Add(string name, decimal? value, StatisticsFigureUnit unit) => Add(name, value, unit, observedAtUtc);

        public void Add(string name, decimal? value, StatisticsFigureUnit unit, DateTime? atUtc) =>
            figures.Add(new StatisticsFigureReadModel(topicSlug + "." + name, value, null, unit, value is null ? null : AsUtc(atUtc)));

        public void AddText(string name, string? text) =>
            figures.Add(new StatisticsFigureReadModel(topicSlug + "." + name, null, text, StatisticsFigureUnit.Text, text is null ? null : AsUtc(observedAtUtc)));

        public StatisticsReadModel ToReadModel() => new(topicSlug, AsUtc(observedAtUtc), figures);

        private static DateTime? AsUtc(DateTime? value) => value is { } time ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : null;
    }
}
