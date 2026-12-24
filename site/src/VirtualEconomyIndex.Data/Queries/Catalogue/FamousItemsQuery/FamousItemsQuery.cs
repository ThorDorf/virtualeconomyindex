#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <inheritdoc cref="IFamousItemsQuery"/>
internal sealed class FamousItemsQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery, IOptions<FamousItemsQueryOptions> options) : IFamousItemsQuery
{
    private const string CacheKeyPrefix = "FamousItems";

    public async Task<IReadOnlyList<FamousItemReadModel>> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        return options.Value.ItemSlugs.TryGetValue(gameSlug, out var slugs)
            ? await cachedQuery.GetOrCreateAsync($"{CacheKeyPrefix}:{gameSlug}", QueryCachePolicyNames.ItemList, [CacheTags.PricesAll], token => ReadAsync(gameSlug, slugs, token), cancellationToken) ?? []
            : [];
    }

    private async Task<FamousItemReadModel[]?> ReadAsync(string gameSlug, string[] slugs, CancellationToken cancellationToken) => await (
            from item in context.Set<Item>().AsNoTracking()
            join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
            join price in context.Set<ReferencePrice>().AsNoTracking() on item.DefaultVariantIdentifier equals (int?)price.VariantIdentifier
            where game.Slug == gameSlug
                && slugs.Contains(item.Slug)
                && item.Status == ItemStatus.Active
                && price.Price != null
                && context.Set<PageIndexState>().Any(state =>
                    state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
            orderby price.Price descending, item.Identifier
            select new FamousItemReadModel(item.Name, item.Slug, item.ImageSourceUrl, price.Price!.Value))
        .ToArrayAsync(cancellationToken);
}
