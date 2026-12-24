#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

internal sealed class MarketplaceItemsQuery(VirtualEconomyIndexDbContext context) : IMarketplaceItemsQuery
{
    public async Task<IReadOnlyDictionary<string, MarketplaceItemReadModel>> GetAsync(
        string gameSlug,
        string marketplaceSlug,
        IReadOnlyCollection<string> externalItemIdentifiers,
        CancellationToken cancellationToken)
    {
        var rows = await (
                from mapping in context.Set<MarketplaceVariantMapping>().AsNoTracking()
                join marketplace in context.Set<Marketplace>() on mapping.MarketplaceIdentifier equals marketplace.Identifier
                join variant in context.Set<ItemVariant>() on mapping.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>() on variant.ItemIdentifier equals item.Identifier
                join game in context.Set<Game>() on item.GameIdentifier equals game.Identifier
                join state in context.Set<PageIndexState>() on (int?)item.Identifier equals state.EntityIdentifier
                where game.Slug == gameSlug && marketplace.Slug == marketplaceSlug
                    && externalItemIdentifiers.Contains(mapping.ExternalItemIdentifier)
                    && state.PageType == PageType.Item && state.State != IndexState.Hidden
                select new { mapping.ExternalItemIdentifier, item.Name, item.ImageSourceUrl, state.UrlPath, item.Slug, item.AttributesJson })
            .ToListAsync(cancellationToken);

        var items = new Dictionary<string, MarketplaceItemReadModel>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            items.TryAdd(row.ExternalItemIdentifier, new MarketplaceItemReadModel(row.Name, row.ImageSourceUrl, row.UrlPath, row.Slug, row.AttributesJson));
        }

        return items;
    }
}
