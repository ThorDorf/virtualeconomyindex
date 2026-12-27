#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Four statements: the game, the items of the collections, the single items and the closes.</summary>
internal sealed class CollectionItemPricesQuery(
    VirtualEconomyIndexDbContext context,
    IDailyClosesQuery dailyCloses,
    ICachedQuery cachedQuery) : ICollectionItemPricesQuery
{
    public async Task<CollectionItemPricesReadModel?> GetAsync(
        string gameSlug,
        IReadOnlyCollection<string> collectionSlugs,
        IReadOnlyCollection<string> itemSlugs,
        DateOnly thenDate,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(collectionSlugs);
        ArgumentNullException.ThrowIfNull(itemSlugs);

        var gameIdentifier = await context.Set<Game>().AsNoTracking()
            .Where(game => game.Slug == gameSlug)
            .Select(game => (short?)game.Identifier)
            .FirstOrDefaultAsync(cancellationToken);
        if (gameIdentifier is not { } identifier)
        {
            return null;
        }

        var day = thenDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return await cachedQuery.GetOrCreateAsync(
            $"CollectionItemPrices:{gameSlug}:{day}:{string.Join(',', collectionSlugs)}:{string.Join(',', itemSlugs)}",
            QueryCachePolicyNames.ItemPage,
            [CacheTags.Prices(identifier), CacheTags.Catalogue(identifier)],
            token => ReadAsync(identifier, collectionSlugs, itemSlugs, thenDate, token),
            cancellationToken);
    }

    private async Task<CollectionItemPricesReadModel?> ReadAsync(
        short gameIdentifier,
        IReadOnlyCollection<string> collectionSlugs,
        IReadOnlyCollection<string> itemSlugs,
        DateOnly thenDate,
        CancellationToken cancellationToken)
    {
        var inCollections = await (
                from collection in context.Set<Collection>().AsNoTracking()
                join member in context.Set<CollectionItem>().AsNoTracking() on collection.Identifier equals member.CollectionIdentifier
                join item in context.Set<Item>().AsNoTracking() on member.ItemIdentifier equals item.Identifier
                join price in context.Set<ReferencePrice>().AsNoTracking() on item.DefaultVariantIdentifier equals (int?)price.VariantIdentifier
                where collection.GameIdentifier == gameIdentifier && collectionSlugs.Contains(collection.Slug) && price.Price > 0
                select new CollectionItemPriceReadModel(
                    collection.Slug, collection.Name, item.Name, item.Slug, item.ImageSourceUrl, price.VariantIdentifier, price.Price!.Value, price.MarketplaceCount, price.ChangePercent24Hours, null))
            .ToListAsync(cancellationToken);
        var single = await (
                from item in context.Set<Item>().AsNoTracking()
                join price in context.Set<ReferencePrice>().AsNoTracking() on item.DefaultVariantIdentifier equals (int?)price.VariantIdentifier
                where item.GameIdentifier == gameIdentifier && itemSlugs.Contains(item.Slug) && price.Price > 0
                select new CollectionItemPriceReadModel(
                    item.Slug, item.Name, item.Name, item.Slug, item.ImageSourceUrl, price.VariantIdentifier, price.Price!.Value, price.MarketplaceCount, price.ChangePercent24Hours, null))
            .ToListAsync(cancellationToken);

        List<CollectionItemPriceReadModel> items = [.. inCollections, .. single];
        var closes = (await dailyCloses.GetAsync([.. items.Select(item => item.VariantIdentifier).Distinct()], thenDate, thenDate, cancellationToken))
            .ToDictionary(close => close.VariantIdentifier, close => close.Price);
        return new CollectionItemPricesReadModel(
            gameIdentifier,
            [.. items.Select(item => item with { PriceThen = closes.TryGetValue(item.VariantIdentifier, out var then) ? then : null })]);
    }
}
