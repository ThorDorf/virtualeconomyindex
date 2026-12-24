#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Two statements for every <see cref="NamesPerStatement"/> names: the items with their prices, then the closes at the start.</summary>
internal sealed class OwnedItemsQuery(VirtualEconomyIndexDbContext context) : IOwnedItemsQuery
{
    private const int NamesPerStatement = 500;

    public async Task<IReadOnlyDictionary<string, OwnedItemReadModel>> GetAsync(
        string gameSlug,
        IReadOnlyCollection<string> marketHashNames,
        DateOnly startFrom,
        DateOnly startUntil,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentNullException.ThrowIfNull(marketHashNames);

        var items = new Dictionary<string, OwnedItemReadModel>(StringComparer.OrdinalIgnoreCase);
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
                        variant.Slug,
                        IsDefault = item.DefaultVariantIdentifier == variant.Identifier,
                        PagePath = context.Set<PageIndexState>()
                            .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                            .Select(state => state.UrlPath)
                            .FirstOrDefault(),
                    })
                .ToListAsync(cancellationToken);

            var identifiers = rows.Select(row => row.Identifier).ToList();
            var closes = await context.Set<ReferencePriceDaily>()
                .AsNoTracking()
                .Where(row => identifiers.Contains(row.VariantIdentifier) && row.PriceDate >= startFrom && row.PriceDate <= startUntil && row.ClosePrice > 0m)
                .Select(row => new { row.VariantIdentifier, Close = row.ClosePrice!.Value })
                .ToListAsync(cancellationToken);
            var startPrices = closes
                .GroupBy(row => row.VariantIdentifier, row => row.Close)
                .ToDictionary(group => group.Key, group => Middle([.. group.Order()]));

            foreach (var row in rows)
            {
                items.TryAdd(row.MarketHashName, new OwnedItemReadModel(
                    row.ItemName,
                    row.Label,
                    row.CategoryPath,
                    row.ImageSourceUrl,
                    row.PagePath,
                    row.PagePath is null || row.IsDefault || string.IsNullOrEmpty(row.Slug) ? row.PagePath : $"{row.PagePath}{row.Slug}/",
                    row.Price,
                    startPrices.TryGetValue(row.Identifier, out var startPrice) ? startPrice : null));
            }
        }

        return items;
    }

    private static decimal Middle(IReadOnlyList<decimal> sorted) => (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2m;
}
