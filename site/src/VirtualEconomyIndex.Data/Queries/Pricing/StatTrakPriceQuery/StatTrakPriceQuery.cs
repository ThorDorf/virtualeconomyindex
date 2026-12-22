#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Two statements when uncached: the game and its pairs, which are matched by the slug of the variant.</summary>
internal sealed class StatTrakPriceQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IStatTrakPriceQuery
{
    private const string CacheKeyPrefix = "StatTrakPrices";

    /// <summary>The slug of a StatTrak variant is the slug of the normal one after this.</summary>
    private const string StatTrakSlugPrefix = "stattrak-";

    public async Task<IReadOnlyList<StatTrakPriceReadModel>> GetAsync(string gameSlug, int minimumMarketplaceCount, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);

        var gameIdentifier = await CachedGameIdentifier.ReadAsync(context, cachedQuery, gameSlug, cancellationToken);

        return gameIdentifier is not { Value: var identifier }
            ? []
            : await cachedQuery.GetOrCreateAsync<IReadOnlyList<StatTrakPriceReadModel>>(
                string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{gameSlug}:{minimumMarketplaceCount}"),
                QueryCachePolicyNames.ItemList,
                [CacheTags.Prices(identifier), CacheTags.Catalogue(identifier)],
                async token => await ReadAsync(identifier, minimumMarketplaceCount, token),
                cancellationToken) ?? [];
    }

    private async Task<List<StatTrakPriceReadModel>> ReadAsync(short gameIdentifier, int minimumMarketplaceCount, CancellationToken cancellationToken)
    {
        var priced =
            from variant in context.Set<ItemVariant>().AsNoTracking()
            join price in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals price.VariantIdentifier
            where variant.GameIdentifier == gameIdentifier && price.Price > 0m && price.MarketplaceCount >= minimumMarketplaceCount
            select new { variant.ItemIdentifier, variant.Slug, variant.Label, Price = price.Price!.Value, price.CalculatedAtUtc };

        var rows = await (
                from statTrak in priced
                where statTrak.Slug.StartsWith(StatTrakSlugPrefix)
                join normal in priced on statTrak.ItemIdentifier equals normal.ItemIdentifier
                where statTrak.Slug == StatTrakSlugPrefix + normal.Slug
                join item in context.Set<Item>().AsNoTracking() on normal.ItemIdentifier equals item.Identifier
                orderby normal.Price descending, item.Name, normal.Slug
                select new
                {
                    item.Name,
                    normal.Label,
                    ItemPagePath = context.Set<PageIndexState>()
                        .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                        .Select(state => state.UrlPath)
                        .FirstOrDefault(),
                    NormalPrice = normal.Price,
                    StatTrakPrice = statTrak.Price,
                    NormalCalculatedAtUtc = normal.CalculatedAtUtc,
                    StatTrakCalculatedAtUtc = statTrak.CalculatedAtUtc,
                })
            .ToListAsync(cancellationToken);

        return [.. rows.Select(row => new StatTrakPriceReadModel(
            row.Name,
            row.Label,
            row.ItemPagePath,
            row.NormalPrice,
            row.StatTrakPrice,
            DateTime.SpecifyKind(
                row.NormalCalculatedAtUtc < row.StatTrakCalculatedAtUtc ? row.NormalCalculatedAtUtc : row.StatTrakCalculatedAtUtc,
                DateTimeKind.Utc)))];
    }
}
