#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Fees;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// Reads the gaps in at most 6 statements: the game, its marketplaces, the prices of every item on them (one short text per
/// item), and the names and pages of the items with the largest gaps. The gap after the seller fee is worked out here, because fees are configuration.
/// </summary>
internal sealed class PriceGapQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider,
    IMarketplaceFeeScheduleProvider feeScheduleProvider) : IPriceGapQuery
{
    private const string CacheKeyPrefix = "PriceGap";
    private const decimal CentsPerUnit = 100m;

    /// <summary>An item can have a gap in every condition, and one without a picture or page is left out.</summary>
    private const int CandidatesPerItem = 8;

    public async Task<PriceGapsReadModel> GetAsync(string gameSlug, PriceGapRules rules, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentNullException.ThrowIfNull(rules);

        var game = await CachedGameIdentifier.ReadAsync(context, cachedQuery, gameSlug, cancellationToken);
        if (game is not { Value: var gameIdentifier })
        {
            return PriceGapsReadModel.None;
        }

        return await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{gameSlug}:{rules}"),
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(gameIdentifier), CacheTags.Catalogue(gameIdentifier)],
            token => ReadAsync(gameIdentifier, rules, token),
            cancellationToken) ?? PriceGapsReadModel.None;
    }

    private async Task<PriceGapsReadModel?> ReadAsync(short gameIdentifier, PriceGapRules rules, CancellationToken cancellationToken)
    {
        // Two worlds of one game are not two shops: only marketplaces that take real money are compared.
        var places = (await context.Set<Marketplace>()
                .AsNoTracking()
                .Where(place => place.IsDisplayed && (place.MarketplaceType == MarketplaceType.PeerToPeer || place.MarketplaceType == MarketplaceType.CommunityMarket))
                .Select(place => new { place.Identifier, place.Slug, place.Name, place.ConnectorName })
                .ToListAsync(cancellationToken))
            .ToDictionary(place => place.Identifier, place =>
            {
                var schedule = feeScheduleProvider.Get(place.ConnectorName).Schedule;
                var isSteam = schedule.FeeModel == MarketplaceFeeModel.SteamExact;
                return new Place(
                    new PriceGapMarketplaceReadModel(place.Slug, place.Name, isSteam || schedule.BuyerFeePercent is not null, isSteam || schedule.SellerFeePercent is not null, 0),
                    schedule,
                    // Money earned on Steam cannot leave it, so selling there is no gain.
                    CanSell: !isSteam && schedule.SellerFeePercent is not null);
            });

        var oldest = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-rules.MaximumAgeMinutes);
        var share = 1m + (rules.MaximumReferenceDistancePercent / 100m);
        var rows = await context.Database.SqlQuery<PriceRow>($"""
            SELECT summary.variant_identifier AS VariantIdentifier,
                GROUP_CONCAT(CONCAT(summary.marketplace_identifier, ':', summary.lowest_price) SEPARATOR ' ') AS Prices,
                MIN(summary.last_seen_at_utc) AS ObservedAtUtc, MAX(reference_price.price) AS ReferencePrice
            FROM item_variants AS variant
            JOIN reference_prices AS reference_price ON reference_price.variant_identifier = variant.identifier
            JOIN marketplace_listing_summaries AS summary ON summary.variant_identifier = variant.identifier
            JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier
                AND marketplace.is_displayed AND marketplace.marketplace_type IN ('PeerToPeer', 'CommunityMarket')
            WHERE variant.game_identifier = {gameIdentifier} AND reference_price.price >= {rules.MinimumPrice}
                AND reference_price.total_quantity >= {rules.MinimumTotalQuantity}
                AND summary.lowest_price BETWEEN reference_price.price / {share} AND reference_price.price * {share}
                AND (summary.quantity IS NULL OR summary.quantity >= {rules.MinimumQuantity})
                AND summary.last_seen_at_utc >= {oldest}
            GROUP BY summary.variant_identifier
            HAVING COUNT(*) > 1
            """).ToListAsync(cancellationToken);

        var trades = new List<Gap>();
        var differences = new List<Gap>();
        var cheapest = new Dictionary<short, int>();
        foreach (var row in rows)
        {
            var asks = row.Prices.Split(' ')
                .Select(price => price.Split(':'))
                .Select(price => (Place: short.Parse(price[0], CultureInfo.InvariantCulture), Cents: ToCents(decimal.Parse(price[1], CultureInfo.InvariantCulture))))
                .Where(ask => places.ContainsKey(ask.Place))
                .Select(ask => (ask.Place, Cost: SellerProceedsCalculator.TotalBuyerPriceCents(ask.Cents, places[ask.Place].Schedule) ?? ask.Cents, ask.Cents))
                .ToList();
            if (asks.Count < 2)
            {
                continue;
            }

            var low = asks.MinBy(ask => ask.Cost);
            cheapest[low.Place] = cheapest.GetValueOrDefault(low.Place) + 1;
            Add(differences, row, low.Place, low.Cost, asks.MaxBy(ask => ask.Cost) is var high ? (high.Place, high.Cost) : default, rules);
            // A place where everybody asks far more than elsewhere is one where nobody buys, so a sale there is no gain.
            var highestSale = row.ReferencePrice * CentsPerUnit * (1m + (rules.MaximumSaleAboveReferencePercent / 100m));
            var sales = asks
                .Where(ask => ask.Place != low.Place && places[ask.Place].CanSell && ask.Cents <= highestSale)
                .Select(ask => (ask.Place, Cents: SellerProceedsCalculator.SellerProceedsCents(ask.Cents, places[ask.Place].Schedule, SteamMarketFeeRates.Default) ?? 0))
                .ToList();
            if (sales.Count > 0)
            {
                Add(trades, row, low.Place, low.Cost, sales.MaxBy(sale => sale.Cents), rules);
            }
        }

        var shown = Largest(trades, rules).Concat(Largest(differences, rules)).Select(gap => gap.VariantIdentifier).Distinct().ToList();
        var items = shown.Count == 0 ? [] : await ReadItemsAsync(shown, cancellationToken);
        return new PriceGapsReadModel(
            gameIdentifier,
            cheapest.Values.Sum(),
            ToModels(trades, items, places, rules),
            ToModels(differences, items, places, rules),
            [.. cheapest.OrderByDescending(entry => entry.Value).Select(entry => places[entry.Key].Model with { CheapestCount = entry.Value })]);
    }

    private static void Add(List<Gap> gaps, PriceRow row, short lowPlace, long lowCents, (short Place, long Cents) high, PriceGapRules rules)
    {
        var percent = (high.Cents - lowCents) * 100m / lowCents;
        if (high.Place != lowPlace && percent >= rules.MinimumGapPercent && percent <= rules.MaximumGapPercent)
        {
            gaps.Add(new Gap(row.VariantIdentifier, lowPlace, lowCents, high.Place, high.Cents, DateTime.SpecifyKind(row.ObservedAtUtc, DateTimeKind.Utc)));
        }
    }

    private static IEnumerable<Gap> Largest(List<Gap> gaps, PriceGapRules rules) =>
        gaps.OrderByDescending(gap => gap.HighCents - gap.LowCents).ThenBy(gap => gap.VariantIdentifier).Take(rules.Count * CandidatesPerItem);

    private static List<PriceGapReadModel> ToModels(
        List<Gap> gaps, Dictionary<int, ItemRow> items, Dictionary<short, Place> places, PriceGapRules rules) =>
        [.. Largest(gaps, rules)
            .Where(gap => items.ContainsKey(gap.VariantIdentifier))
            .DistinctBy(gap => items[gap.VariantIdentifier].ItemSlug)
            .Take(rules.Count)
            .Select(gap => (Gap: gap, Item: items[gap.VariantIdentifier]))
            .Select(entry => new PriceGapReadModel(
                entry.Gap.VariantIdentifier,
                entry.Item.ItemName,
                entry.Item.ItemSlug,
                entry.Item.VariantLabel,
                entry.Item.VariantSlug,
                entry.Item.ImageSourceUrl,
                entry.Item.PagePath,
                places[entry.Gap.LowPlace].Model,
                entry.Gap.LowCents / CentsPerUnit,
                places[entry.Gap.HighPlace].Model,
                entry.Gap.HighCents / CentsPerUnit,
                entry.Gap.ObservedAtUtc))];

    /// <summary>The items with a picture and a page that is open to visitors: that of the variant, else that of the item.</summary>
    private async Task<Dictionary<int, ItemRow>> ReadItemsAsync(List<int> variantIdentifiers, CancellationToken cancellationToken)
    {
        var rows = await (
            from variant in context.Set<ItemVariant>().AsNoTracking()
            where variantIdentifiers.Contains(variant.Identifier)
            join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
            where item.ImageSourceUrl != null && item.ImageSourceUrl != string.Empty
            select new { variant.Identifier, variant.ItemIdentifier, ItemName = item.Name, ItemSlug = item.Slug, variant.Label, VariantSlug = variant.Slug, item.ImageSourceUrl })
            .ToListAsync(cancellationToken);
        var variantPaths = await ReadPathsAsync(PageType.Variant, [.. rows.Select(row => (int?)row.Identifier)], cancellationToken);
        var itemPaths = await ReadPathsAsync(PageType.Item, [.. rows.Select(row => (int?)row.ItemIdentifier).Distinct()], cancellationToken);
        return rows
            .Select(row => (Row: row, Path: variantPaths.GetValueOrDefault(row.Identifier) ?? itemPaths.GetValueOrDefault(row.ItemIdentifier)))
            .Where(entry => entry.Path is not null)
            .ToDictionary(
                entry => entry.Row.Identifier,
                entry => new ItemRow(entry.Row.ItemName, entry.Row.ItemSlug, entry.Row.Label, entry.Row.VariantSlug, entry.Row.ImageSourceUrl, entry.Path!));
    }

    private Task<Dictionary<int, string>> ReadPathsAsync(PageType pageType, List<int?> identifiers, CancellationToken cancellationToken) =>
        context.Set<PageIndexState>()
            .AsNoTracking()
            .Where(state => state.PageType == pageType && identifiers.Contains(state.EntityIdentifier) && state.State != IndexState.Hidden)
            .Select(state => new { state.EntityIdentifier, state.UrlPath })
            .ToDictionaryAsync(state => state.EntityIdentifier!.Value, state => state.UrlPath, cancellationToken);

    private static long ToCents(decimal amount) => (long)decimal.Round(amount * CentsPerUnit, 0, MidpointRounding.AwayFromZero);

    private sealed record Place(PriceGapMarketplaceReadModel Model, MarketplaceFeeSchedule Schedule, bool CanSell);

    private sealed record Gap(int VariantIdentifier, short LowPlace, long LowCents, short HighPlace, long HighCents, DateTime ObservedAtUtc);

    private sealed record ItemRow(string ItemName, string ItemSlug, string VariantLabel, string VariantSlug, string? ImageSourceUrl, string PagePath);

    private sealed record PriceRow(int VariantIdentifier, string Prices, DateTime ObservedAtUtc, decimal ReferencePrice);
}
