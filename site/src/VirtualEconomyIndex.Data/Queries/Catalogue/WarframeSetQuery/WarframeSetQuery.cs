#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Three statements when uncached. The parts are stored with the set only, so the set of a part is found by its key:
/// <c>frost_prime_chassis</c> can belong to <c>frost_set</c> or <c>frost_prime_set</c>, and the one that lists it is right.
/// </summary>
internal sealed class WarframeSetQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IWarframeSetQuery
{
    private const string SetSuffix = "_set";

    public Task<WarframeSetReadModel?> GetAsync(int itemIdentifier, short gameIdentifier, CancellationToken cancellationToken) => cachedQuery.GetOrCreateAsync(
        string.Create(CultureInfo.InvariantCulture, $"WarframeSet:{itemIdentifier}"),
        QueryCachePolicyNames.ItemPage,
        [CacheTags.Item(itemIdentifier), CacheTags.Prices(gameIdentifier)],
        token => ReadAsync(itemIdentifier, gameIdentifier, token),
        cancellationToken);

    private async Task<WarframeSetReadModel?> ReadAsync(int itemIdentifier, short gameIdentifier, CancellationToken cancellationToken)
    {
        var key = await context.Set<Item>().AsNoTracking()
            .Where(item => item.Identifier == itemIdentifier).Select(item => item.SourceKey).FirstOrDefaultAsync(cancellationToken);
        if (key is null)
        {
            return null;
        }

        var setKeys = key.EndsWith(SetSuffix, StringComparison.Ordinal)
            ? [key]
            : Enumerable.Range(1, key.Length - 1).Where(index => key[index] == '_').Select(index => key[..index] + SetSuffix).ToList();
        var sets = await ReadItemsAsync(gameIdentifier, setKeys, cancellationToken);
        foreach (var set in sets)
        {
            var parts = GameAttributeSerializer.Deserialize<WarframeVariant>(set.AttributesJson)?.Parts ?? [];
            if (parts.Count == 0 || (set.SourceKey != key && parts.All(part => part.SourceKey != key)))
            {
                continue;
            }

            var items = (await ReadItemsAsync(gameIdentifier, [.. parts.Select(part => part.SourceKey)], cancellationToken))
                .ToDictionary(item => item.SourceKey, StringComparer.Ordinal);
            return new WarframeSetReadModel(
                ToReadModel(set, 1),
                [
                    .. parts.Select(part => items.TryGetValue(part.SourceKey, out var item)
                        ? ToReadModel(item, part.Quantity)
                        : new WarframeSetItemReadModel(null, CultureInfo.InvariantCulture.TextInfo.ToTitleCase(part.SourceKey.Replace('_', ' ')), null, part.Quantity, null)),
                ]);
        }

        return null;
    }

    private async Task<List<PricedItem>> ReadItemsAsync(short gameIdentifier, List<string> sourceKeys, CancellationToken cancellationToken) => await (
            from item in context.Set<Item>().AsNoTracking()
            where item.GameIdentifier == gameIdentifier && sourceKeys.Contains(item.SourceKey)
            join variant in context.Set<ItemVariant>().AsNoTracking() on item.DefaultVariantIdentifier equals variant.Identifier
            join price in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals price.VariantIdentifier into prices
            from price in prices.DefaultIfEmpty()
            select new PricedItem(
                item.Identifier,
                item.SourceKey,
                item.Name,
                item.Slug,
                variant.AttributesJson,
                (decimal?)price!.Price,
                context.Set<PageIndexState>().Any(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)))
        .ToListAsync(cancellationToken);

    private static WarframeSetItemReadModel ToReadModel(PricedItem item, int quantity) =>
        new(item.Identifier, item.Name, item.IsPageServed ? item.Slug : null, quantity, item.Price);

    private sealed record PricedItem(int Identifier, string SourceKey, string Name, string Slug, string? AttributesJson, decimal? Price, bool IsPageServed);
}
