using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the rows in at most 3 statements: the game, the items and the prices of the other variants.</summary>
internal sealed class ItemListRowQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IItemListRowQuery
{
    private static readonly Dictionary<string, decimal?> NoVariantPrices = [];

    private const string CacheKeyPrefix = "ItemListRow";
    private const string GameCacheKeyPrefix = "ItemListRowGame";
    private const string GroupsCacheKeyPrefix = "ItemListGroups";

    public async Task<IReadOnlyList<ItemListRowReadModel>> GetAsync(
        string gameSlug,
        string categoryPath,
        IReadOnlyList<string> variantSlugs,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentException.ThrowIfNullOrEmpty(categoryPath);
        ArgumentNullException.ThrowIfNull(variantSlugs);

        if (await FindGameAsync(gameSlug, cancellationToken) is not { } game)
        {
            return [];
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{categoryPath}:{string.Join(',', variantSlugs)}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
            async token => await ReadAsync(game, categoryPath, variantSlugs.ToList(), token),
            cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<ItemListGroupReadModel>> GetGroupsAsync(string gameSlug, int maximumCount, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);

        if (await FindGameAsync(gameSlug, cancellationToken) is not { } game)
        {
            return [];
        }

        return await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{GroupsCacheKeyPrefix}:{gameSlug}:{maximumCount}"),
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
            async token => await context.Database.SqlQuery<ItemListGroupReadModel>($"""
                SELECT ranked.path AS CategoryPath, top.name AS CategoryName, ranked.image_source_url AS ImageSourceUrl
                FROM (
                    SELECT SUBSTRING_INDEX(category.path, '/', 1) AS path, item.image_source_url, reference_price.price,
                        ROW_NUMBER() OVER (
                            PARTITION BY SUBSTRING_INDEX(category.path, '/', 1)
                            ORDER BY reference_price.price DESC, item.identifier) AS position
                    FROM items AS item
                    JOIN item_categories AS category ON category.identifier = item.category_identifier
                    JOIN reference_prices AS reference_price ON reference_price.variant_identifier = item.default_variant_identifier
                    WHERE item.game_identifier = {game.Identifier} AND reference_price.price IS NOT NULL
                ) AS ranked
                JOIN item_categories AS top ON top.game_identifier = {game.Identifier} AND top.path = ranked.path
                WHERE ranked.position = 1
                ORDER BY ranked.price DESC, ranked.path
                LIMIT {maximumCount}
                """).ToArrayAsync(token),
            cancellationToken) ?? [];
    }

    public async Task<IReadOnlyDictionary<int, string>> GetPicturesAsync(IReadOnlyCollection<int> itemIdentifiers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(itemIdentifiers);
        var identifiers = itemIdentifiers.Distinct().ToList();
        return identifiers.Count == 0
            ? new Dictionary<int, string>()
            : await context.Set<Item>()
                .AsNoTracking()
                .Where(item => identifiers.Contains(item.Identifier) && item.ImageSourceUrl != null)
                .Select(item => new { item.Identifier, item.ImageSourceUrl })
                .ToDictionaryAsync(item => item.Identifier, item => item.ImageSourceUrl!, cancellationToken);
    }

    private Task<GameKey?> FindGameAsync(string gameSlug, CancellationToken cancellationToken) => cachedQuery.GetOrCreateAsync(
        $"{GameCacheKeyPrefix}:{gameSlug}",
        QueryCachePolicyNames.ItemList,
        [],
        token => context.Set<Game>()
            .AsNoTracking()
            .Where(candidate => candidate.Slug == gameSlug)
            .Select(candidate => new GameKey(candidate.Identifier, candidate.EconomyType == EconomyType.TradingCards))
            .FirstOrDefaultAsync(token),
        cancellationToken);

    private async Task<ItemListRowReadModel[]> ReadAsync(GameKey game, string categoryPath, List<string> variantSlugs, CancellationToken cancellationToken)
    {
        var prefix = categoryPath + "/";
        var gameIdentifier = game.Identifier;
        var items =
            from item in context.Set<Item>().AsNoTracking()
            join category in context.Set<ItemCategory>().AsNoTracking() on item.CategoryIdentifier equals (int?)category.Identifier
            where category.GameIdentifier == gameIdentifier
                && (category.Path == categoryPath || category.Path.StartsWith(prefix))
                && item.DefaultVariantIdentifier != null
            select new { Item = item, Category = category };
        var hasCards = game.HasTradingCards;
        var rows = await (
                from row in items
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on row.Item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier into referencePrices
                from referencePrice in referencePrices.DefaultIfEmpty()
                select new
                {
                    row.Item.Identifier,
                    row.Item.Name,
                    CategoryPath = row.Category.Path,
                    CategoryName = row.Category.Name,
                    RarityKey = (string?)row.Item.Rarity!.RarityKey,
                    RarityName = (string?)row.Item.Rarity.Name,
                    ColourHex = (string?)row.Item.Rarity.ColourHex,
                    SortOrder = (int?)row.Item.Rarity.SortOrder,
                    AttributesJson = hasCards && row.Item.Rarity == null ? row.Item.AttributesJson : null,
                    referencePrice!.Price,
                })
            .ToListAsync(cancellationToken);

        var variantPrices = new Dictionary<int, Dictionary<string, decimal?>>();
        if (variantSlugs.Count > 0)
        {
            var variants = await (
                    from row in items
                    join variant in context.Set<ItemVariant>().AsNoTracking() on row.Item.Identifier equals variant.ItemIdentifier
                    join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                        on variant.Identifier equals referencePrice.VariantIdentifier into referencePrices
                    from referencePrice in referencePrices.DefaultIfEmpty()
                    where variantSlugs.Contains(variant.Slug)
                    select new { variant.ItemIdentifier, variant.Slug, referencePrice!.Price })
                .ToListAsync(cancellationToken);
            variantPrices = variants
                .GroupBy(variant => variant.ItemIdentifier)
                .ToDictionary(item => item.Key, item => item.ToDictionary(variant => variant.Slug, variant => (decimal?)variant.Price, StringComparer.Ordinal));
        }

        // Thousands of items share a few rarities, so one object of each is kept.
        var rarities = new Dictionary<string, ItemListRarityReadModel>(StringComparer.Ordinal);
        ItemListRarityReadModel Shared(string key, string name, string? colourHex, int sortOrder) =>
            rarities.TryGetValue(key, out var known) ? known : rarities[key] = new ItemListRarityReadModel(key, name, colourHex, sortOrder);

        return rows
            .Select(row => new ItemListRowReadModel(
                row.Identifier,
                row.Name,
                row.CategoryPath,
                row.CategoryName,
                row is { RarityKey: { } key, RarityName: { } name }
                    ? Shared(key, name, row.ColourHex, row.SortOrder ?? 0)
                    : TradingCardRarity.Read(row.AttributesJson) is { } printed ? Shared(printed, printed, null, 0) : null,
                row.Price,
                variantPrices.GetValueOrDefault(row.Identifier) ?? NoVariantPrices))
            .ToArray();
    }

    private sealed record GameKey(short Identifier, bool HasTradingCards);
}
