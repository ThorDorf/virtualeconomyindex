#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>Three statements: the displayed marketplaces, the prices per game and marketplace, and the lowest asks per game and marketplace.</summary>
internal sealed class GameMarketplacesQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    IGameListQuery gameListQuery,
    IOptions<FreshnessOptions> freshnessOptions,
    TimeProvider timeProvider) : IGameMarketplacesQuery
{
    private const string CacheKey = "GameMarketplaces";
    private const int ShareDecimals = 4;

    public async Task<IReadOnlyList<GameMarketplacesReadModel>> GetAsync(CancellationToken cancellationToken) =>
        await cachedQuery.GetOrCreateAsync(CacheKey, QueryCachePolicyNames.Marketplace, [CacheTags.PricesAll], ReadAsync, cancellationToken) ?? [];

    private async Task<GameMarketplacesReadModel[]?> ReadAsync(CancellationToken cancellationToken)
    {
        var games = (await gameListQuery.GetAsync(cancellationToken)).Games;
        var marketplaces = await context.Set<Marketplace>()
            .AsNoTracking()
            .Where(marketplace => marketplace.IsDisplayed)
            .Select(marketplace => new { marketplace.Identifier, marketplace.Name, marketplace.Slug, marketplace.MarketplaceType })
            .ToDictionaryAsync(marketplace => marketplace.Identifier, cancellationToken);

        var expiredBeforeUtc = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-freshnessOptions.Value.ExpiredAfterMinutes);
        var prices = await (
                from summary in context.Set<MarketplaceListingSummary>().AsNoTracking()
                join variant in context.Set<ItemVariant>().AsNoTracking() on summary.VariantIdentifier equals variant.Identifier
                where summary.LowestPrice != null && summary.LastSeenAtUtc >= expiredBeforeUtc
                group summary by new { variant.GameIdentifier, summary.MarketplaceIdentifier } into place
                select new
                {
                    place.Key.GameIdentifier,
                    place.Key.MarketplaceIdentifier,
                    Count = place.Count(),
                    LastSeenAtUtc = place.Max(summary => summary.LastSeenAtUtc),
                })
            .ToListAsync(cancellationToken);
        var cheapest = await (
                from price in context.Set<ReferencePrice>().AsNoTracking()
                join variant in context.Set<ItemVariant>().AsNoTracking() on price.VariantIdentifier equals variant.Identifier
                where price.Price != null && price.LowestMarketplaceIdentifier != null
                group price by new { variant.GameIdentifier, MarketplaceIdentifier = price.LowestMarketplaceIdentifier!.Value } into place
                select new { place.Key.GameIdentifier, place.Key.MarketplaceIdentifier, Count = place.Count() })
            .ToListAsync(cancellationToken);

        var result = new List<GameMarketplacesReadModel>();
        foreach (var game in games)
        {
            var cheapestCounts = cheapest.Where(row => row.GameIdentifier == game.GameIdentifier).ToDictionary(row => row.MarketplaceIdentifier, row => row.Count);
            var total = cheapestCounts.Values.Sum();
            var places = prices
                .Where(row => row.GameIdentifier == game.GameIdentifier && marketplaces.ContainsKey(row.MarketplaceIdentifier))
                .Select(row =>
                {
                    var count = cheapestCounts.GetValueOrDefault(row.MarketplaceIdentifier);
                    return new GameMarketplaceReadModel(
                        row.MarketplaceIdentifier,
                        marketplaces[row.MarketplaceIdentifier].Name,
                        marketplaces[row.MarketplaceIdentifier].Slug,
                        row.Count,
                        count,
                        total == 0 ? 0m : decimal.Round((decimal)count / total, ShareDecimals, MidpointRounding.AwayFromZero),
                        DateTime.SpecifyKind(row.LastSeenAtUtc, DateTimeKind.Utc),
                        marketplaces[row.MarketplaceIdentifier].MarketplaceType is not (MarketplaceType.InGameExchange or MarketplaceType.PriceAggregator));
                })
                .OrderByDescending(place => place.PriceCount)
                .ThenBy(place => place.Name, StringComparer.Ordinal)
                .ToList();
            if (places.Count > 0)
            {
                result.Add(new GameMarketplacesReadModel(game.Slug, game.Name, places));
            }
        }

        return [.. result];
    }
}
