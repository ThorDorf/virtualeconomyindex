#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Three statements for every <see cref="NamesPerStatement"/> names: the items with their prices, the closes at the start, the offers now.</summary>
internal sealed class OwnedItemsQuery(
    VirtualEconomyIndexDbContext context,
    TimeProvider timeProvider,
    IOptions<FreshnessOptions> freshnessOptions) : IOwnedItemsQuery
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
                        CheapestPrice = price.LowestPrice ?? price.Price!.Value,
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

            var offers = await ReadOffersAsync(identifiers, cancellationToken);
            foreach (var row in rows)
            {
                items.TryAdd(row.MarketHashName, new OwnedItemReadModel(
                    row.Identifier,
                    row.ItemName,
                    row.Label,
                    row.CategoryPath,
                    row.ImageSourceUrl,
                    row.PagePath,
                    row.PagePath is null || row.IsDefault || string.IsNullOrEmpty(row.Slug) ? row.PagePath : $"{row.PagePath}{row.Slug}/",
                    row.Price,
                    row.CheapestPrice,
                    startPrices.TryGetValue(row.Identifier, out var startPrice) ? startPrice : null,
                    [.. offers[row.Identifier]]));
            }
        }

        return items;
    }

    public async Task<IReadOnlyDictionary<int, OwnedItemPictureReadModel>> GetPicturesAsync(IReadOnlyCollection<int> variantIdentifiers, CancellationToken cancellationToken) =>
        await (
                from variant in context.Set<ItemVariant>().AsNoTracking()
                join item in context.Set<Item>() on variant.ItemIdentifier equals item.Identifier
                where variantIdentifiers.Contains(variant.Identifier)
                select new
                {
                    variant.Identifier,
                    Picture = new OwnedItemPictureReadModel(item.Name, variant.Label, item.Category!.Path, item.ImageSourceUrl),
                })
            .ToDictionaryAsync(row => row.Identifier, row => row.Picture, cancellationToken);

    private async Task<ILookup<int, OwnedItemOffer>> ReadOffersAsync(List<int> variantIdentifiers, CancellationToken cancellationToken)
    {
        var seenSince = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-freshnessOptions.Value.ExpiredAfterMinutes);
        var offers = await (
                from summary in context.Set<MarketplaceListingSummary>().AsNoTracking()
                join marketplace in context.Set<Marketplace>() on summary.MarketplaceIdentifier equals marketplace.Identifier
                where variantIdentifiers.Contains(summary.VariantIdentifier)
                    && marketplace.IsDisplayed
                    && summary.LowestPrice > 0m
                    && summary.Quantity != 0
                    && summary.LastSeenAtUtc >= seenSince
                select new { summary.VariantIdentifier, Offer = new OwnedItemOffer(marketplace.ConnectorName, marketplace.Name, summary.LowestPrice!.Value) })
            .ToListAsync(cancellationToken);
        return offers.ToLookup(row => row.VariantIdentifier, row => row.Offer);
    }

    private static decimal Middle(IReadOnlyList<decimal> sorted) => (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2m;
}
