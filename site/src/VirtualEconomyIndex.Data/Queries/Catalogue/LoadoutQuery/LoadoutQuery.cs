using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One statement; the caller keeps the answer together with what it makes of it.</summary>
internal sealed class LoadoutQuery(VirtualEconomyIndexDbContext context) : ILoadoutQuery
{
    public async Task<IReadOnlyList<LoadoutPriceReadModel>> GetAsync(
        short gameIdentifier,
        IReadOnlyCollection<string> itemSlugs,
        IReadOnlyCollection<string> variantSlugs,
        int minimumMarketplaceCount,
        DateTime calculatedSinceUtc,
        CancellationToken cancellationToken) =>
        await (
                from item in context.Set<Item>().AsNoTracking()
                join variant in context.Set<ItemVariant>().AsNoTracking() on item.Identifier equals variant.ItemIdentifier
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals referencePrice.VariantIdentifier
                join page in context.Set<PageIndexState>().AsNoTracking() on item.Identifier equals page.EntityIdentifier
                where item.GameIdentifier == gameIdentifier
                    && itemSlugs.Contains(item.Slug)
                    && variantSlugs.Contains(variant.Slug)
                    && item.ImageSourceUrl != null
                    && page.PageType == PageType.Item
                    && page.State != IndexState.Hidden
                    && referencePrice.Price > 0
                    && referencePrice.MarketplaceCount >= minimumMarketplaceCount
                    && referencePrice.CalculatedAtUtc >= calculatedSinceUtc
                orderby item.Slug, variant.SortOrder, variant.Identifier
                select new LoadoutPriceReadModel(item.Slug, item.Name, page.UrlPath, item.ImageSourceUrl!, variant.Label, referencePrice.Price!.Value))
            .ToListAsync(cancellationToken);
}
