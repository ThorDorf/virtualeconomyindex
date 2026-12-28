#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One statement for every <see cref="NamesPerStatement"/> names.</summary>
internal sealed class InventoryPricesQuery(VirtualEconomyIndexDbContext context) : IInventoryPricesQuery
{
    private const int NamesPerStatement = 500;

    public async Task<IReadOnlyDictionary<string, InventoryPriceReadModel>> GetAsync(
        string gameSlug,
        IReadOnlyCollection<string> marketHashNames,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentNullException.ThrowIfNull(marketHashNames);

        var items = new Dictionary<string, InventoryPriceReadModel>(StringComparer.OrdinalIgnoreCase);
        foreach (var names in marketHashNames.Chunk(NamesPerStatement))
        {
            var rows = await (
                    from variant in context.Set<ItemVariant>().AsNoTracking()
                    join game in context.Set<Game>() on variant.GameIdentifier equals game.Identifier
                    join item in context.Set<Item>() on variant.ItemIdentifier equals item.Identifier
                    join price in context.Set<ReferencePrice>() on variant.Identifier equals price.VariantIdentifier
                    where game.Slug == gameSlug && names.Contains(variant.MarketHashName!) && price.Price > 0m
                    select new
                    {
                        variant.Identifier,
                        MarketHashName = variant.MarketHashName!,
                        ItemName = item.Name,
                        variant.Label,
                        item.ImageSourceUrl,
                        CategoryPath = item.Category!.Path,
                        Price = price.Price!.Value,
                        price.ChangePercent24Hours,
                        variant.Slug,
                        IsDefault = item.DefaultVariantIdentifier == variant.Identifier,
                        PagePath = context.Set<PageIndexState>()
                            .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                            .Select(state => state.UrlPath)
                            .FirstOrDefault(),
                    })
                .ToListAsync(cancellationToken);
            foreach (var row in rows)
            {
                items.TryAdd(row.MarketHashName, new InventoryPriceReadModel(
                    row.Identifier,
                    row.ItemName,
                    row.Label,
                    row.CategoryPath,
                    row.ImageSourceUrl,
                    row.PagePath is null || row.IsDefault || string.IsNullOrEmpty(row.Slug) ? row.PagePath : $"{row.PagePath}{row.Slug}/",
                    row.Price,
                    row.ChangePercent24Hours));
            }
        }

        return items;
    }
}
