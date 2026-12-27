#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One statement when uncached.</summary>
internal sealed class OtherRankQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IOtherRankQuery
{
    public async Task<IReadOnlyDictionary<string, OtherRankReadModel>> GetAsync(short gameIdentifier, string categoryPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(categoryPath);
        var ranks = await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"OtherRank:{gameIdentifier}:{categoryPath}"),
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(gameIdentifier), CacheTags.Catalogue(gameIdentifier)],
            token => ReadAsync(gameIdentifier, categoryPath, token),
            cancellationToken);
        return (ranks ?? []).DistinctBy(rank => rank.ItemSlug, StringComparer.Ordinal).ToDictionary(rank => rank.ItemSlug, StringComparer.Ordinal);
    }

    private async Task<List<OtherRankReadModel>?> ReadAsync(short gameIdentifier, string categoryPath, CancellationToken cancellationToken) => await (
            from item in context.Set<Item>().AsNoTracking()
            where item.GameIdentifier == gameIdentifier && item.Category!.Path == categoryPath
            join variant in context.Set<ItemVariant>().AsNoTracking() on item.Identifier equals variant.ItemIdentifier
            where variant.Identifier != item.DefaultVariantIdentifier
            join price in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals price.VariantIdentifier
            where price.Price != null
            orderby item.Slug, variant.Identifier
            select new OtherRankReadModel(item.Slug, variant.Label, price.Price!.Value))
        .ToListAsync(cancellationToken);
}
