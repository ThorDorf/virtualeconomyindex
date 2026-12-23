#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Reads a ranking in at most 4 statements when uncached: the game, the category, everything below it, and the variants.</summary>
internal sealed class PriceRankingQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IPriceRankingQuery
{
    private const string CacheKeyPrefix = "PriceRanking";

    /// <summary>
    /// An item has up to ten variants (five exteriors, each with and without StatTrak), and all of them can rank before the next
    /// item. This many variants per wanted item are read so that enough different items remain.
    /// </summary>
    private const int VariantsPerItem = 10;

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<PriceRankingReadModel?> GetAsync(PriceRankingRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrEmpty(request.GameSlug);

        var gameIdentifier = await CachedGameIdentifier.ReadAsync(context, cachedQuery, request.GameSlug, cancellationToken);

        return gameIdentifier is not { Value: var identifier }
            ? null
            : await cachedQuery.GetOrCreateAsync(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{CacheKeyPrefix}:{request.GameSlug}:{request.CategoryPath}:{request.Direction}:{request.MinimumMarketplaceCount}:{request.ItemCount}:{request.NamePart}"),
                QueryCachePolicyNames.ItemList,
                [CacheTags.Prices(identifier), CacheTags.Catalogue(identifier)],
                token => ReadAsync(identifier, request, token),
                cancellationToken);
    }

    private async Task<PriceRankingReadModel?> ReadAsync(short gameIdentifier, PriceRankingRequest request, CancellationToken cancellationToken)
    {
        var items = context.Set<Item>().AsNoTracking().Where(item => item.GameIdentifier == gameIdentifier);
        if (request.NamePart is { } namePart)
        {
            items = items.Where(item => item.Name.Contains(namePart));
        }

        string? categoryName = null;
        if (request.CategoryPath is { } categoryPath)
        {
            var categories = context.Set<ItemCategory>().AsNoTracking().Where(category => category.GameIdentifier == gameIdentifier);
            categoryName = await categories
                .Where(category => category.Path == categoryPath)
                .Select(category => category.Name)
                .FirstOrDefaultAsync(cancellationToken);
            if (categoryName is null)
            {
                return null;
            }

            var prefix = categoryPath + "/";
            var categoryIdentifiers = await categories
                .Where(category => category.Path == categoryPath || category.Path.StartsWith(prefix))
                .Select(category => (int?)category.Identifier)
                .ToListAsync(cancellationToken);
            items = items.Where(item => categoryIdentifiers.Contains(item.CategoryIdentifier));
        }

        var minimumMarketplaceCount = request.MinimumMarketplaceCount;
        var variants =
            from item in items
            join variant in context.Set<ItemVariant>().AsNoTracking() on item.Identifier equals variant.ItemIdentifier
            join price in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals price.VariantIdentifier
            where price.Price != null && price.LowestPrice != null && price.MarketplaceCount >= minimumMarketplaceCount
            join marketplace in context.Set<Marketplace>().AsNoTracking()
                on price.LowestMarketplaceIdentifier equals (short?)marketplace.Identifier into marketplaces
            from marketplace in marketplaces.DefaultIfEmpty()
            select new
            {
                item.Identifier,
                item.Name,
                item.Slug,
                VariantLabel = variant.Label,
                VariantSlug = variant.Slug,
                Price = price.Price!.Value,
                LowestPrice = price.LowestPrice!.Value,
                price.ChangePercent7Days,
                price.ChangePercent30Days,
                price.MarketplaceCount,
                price.CalculatedAtUtc,
                MarketplaceName = (string?)marketplace!.Name,
                MarketplaceSlug = (string?)marketplace.Slug,
                ItemPagePath = context.Set<PageIndexState>()
                    .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                    .Select(state => state.UrlPath)
                    .FirstOrDefault(),
            };
        var ordered = request.Direction == PriceRankingDirection.Cheapest
            ? variants.OrderBy(row => row.Price).ThenBy(row => row.Name).ThenBy(row => row.VariantSlug)
            : variants.OrderByDescending(row => row.Price).ThenBy(row => row.Name).ThenBy(row => row.VariantSlug);
        var rows = await ordered.Take(request.ItemCount * VariantsPerItem).ToListAsync(cancellationToken);

        return new PriceRankingReadModel(
            categoryName,
            [.. rows
                .DistinctBy(row => row.Identifier)
                .Take(request.ItemCount)
                .Select(row =>
                {
                    var calculatedAtUtc = DateTime.SpecifyKind(row.CalculatedAtUtc, DateTimeKind.Utc);
                    return new PriceRankingRowReadModel(
                        row.Name,
                        row.VariantLabel,
                        row.Slug,
                        row.VariantSlug,
                        row.ItemPagePath,
                        new PriceReadModel(row.Price, ReferenceCurrencyCode, null, null, calculatedAtUtc),
                        row.MarketplaceName is null ? null : new PriceReadModel(row.LowestPrice, ReferenceCurrencyCode, row.MarketplaceName, null, calculatedAtUtc),
                        row.ChangePercent7Days,
                        row.ChangePercent30Days,
                        row.MarketplaceCount,
                        row.MarketplaceSlug);
                })]);
    }
}
