#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// Reads the items in at most 3 statements when uncached: the game, the newest day with prices and the items of that day.
/// The result is cached without a price tag, because the closing prices of a finished day do not change with a price update.
/// </summary>
internal sealed class HigherOrLowerItemsQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IHigherOrLowerItemsQuery
{
    private const string CacheKeyPrefix = "HigherOrLowerItems";

    public async Task<HigherOrLowerItemsReadModel?> GetAsync(HigherOrLowerItemsRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrEmpty(request.GameSlug);

        return await cachedQuery.GetOrCreateAsync(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{CacheKeyPrefix}:{request.GameSlug}:{request.OldestPriceDate:yyyyMMdd}:{request.NewestPriceDate:yyyyMMdd}:{request.MinimumPrice}:{request.MinimumMarketplaceCount}:{request.MinimumQuantity}:{request.MaximumItemCount}"),
            QueryCachePolicyNames.Tool,
            [],
            token => ReadAsync(request, token),
            cancellationToken);
    }

    private async Task<HigherOrLowerItemsReadModel?> ReadAsync(HigherOrLowerItemsRequest request, CancellationToken cancellationToken)
    {
        var gameIdentifier = await context.Set<Game>()
            .AsNoTracking()
            .Where(game => game.Slug == request.GameSlug)
            .Select(game => (short?)game.Identifier)
            .FirstOrDefaultAsync(cancellationToken);
        if (gameIdentifier is null)
        {
            return null;
        }

        var priceDate = await ReadNewestPriceDateAsync(request, cancellationToken);
        if (priceDate is null)
        {
            return null;
        }

        var items = await ReadItemsAsync(gameIdentifier.Value, priceDate.Value, request, cancellationToken);
        return new HigherOrLowerItemsReadModel(gameIdentifier.Value, priceDate.Value, items);
    }

    private async Task<DateOnly?> ReadNewestPriceDateAsync(HigherOrLowerItemsRequest request, CancellationToken cancellationToken)
    {
        var oldest = request.OldestPriceDate;
        var newest = request.NewestPriceDate;

        // The Oracle provider cannot read a DATE column into DateOnly, so the parts are read.
        var parts = await context.Set<ReferencePriceDaily>()
            .AsNoTracking()
            .Where(daily => daily.PriceDate >= oldest
                && daily.PriceDate <= newest
                && daily.HistoryBasis == HistoryBasis.Archive
                && daily.ClosePrice != null)
            .OrderByDescending(daily => daily.PriceDate)
            .Select(daily => new { daily.PriceDate.Year, daily.PriceDate.Month, daily.PriceDate.Day })
            .FirstOrDefaultAsync(cancellationToken);
        return parts is null ? null : new DateOnly(parts.Year, parts.Month, parts.Day);
    }

    private Task<List<HigherOrLowerItemReadModel>> ReadItemsAsync(
        short gameIdentifier,
        DateOnly priceDate,
        HigherOrLowerItemsRequest request,
        CancellationToken cancellationToken)
    {
        var minimumPrice = request.MinimumPrice;
        var minimumMarketplaceCount = request.MinimumMarketplaceCount;
        var minimumQuantity = request.MinimumQuantity;

        // The daily rollup carries the last price of an item that is no longer for sale forward for ever. Such an item is left
        // out, unless its price disappeared after the day was over: a round does not change while people play it.
        var dayEndUtc = priceDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        return (
                from daily in context.Set<ReferencePriceDaily>().AsNoTracking()
                where daily.PriceDate == priceDate
                    && daily.HistoryBasis == HistoryBasis.Archive
                    && daily.ClosePrice != null
                    && daily.ClosePrice >= minimumPrice
                    && daily.MarketplaceCount >= minimumMarketplaceCount
                    && daily.TotalQuantity >= minimumQuantity
                join item in context.Set<Item>().AsNoTracking() on (int?)daily.VariantIdentifier equals item.DefaultVariantIdentifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on daily.VariantIdentifier equals variant.Identifier
                join current in context.Set<ReferencePrice>().AsNoTracking() on daily.VariantIdentifier equals current.VariantIdentifier
                where (current.Price != null || current.PriceChangedAtUtc >= dayEndUtc)
                    && item.GameIdentifier == gameIdentifier
                    && item.ImageSourceUrl != null
                    && item.ImageSourceUrl != string.Empty
                orderby daily.ListedValue descending, daily.VariantIdentifier
                select new HigherOrLowerItemReadModel(
                    daily.VariantIdentifier,
                    item.Name,
                    variant.Label,
                    item.ImageSourceUrl!,
                    daily.ClosePrice!.Value,
                    context.Set<PageIndexState>()
                        .Where(state => state.PageType == PageType.Item
                            && state.EntityIdentifier == item.Identifier
                            && state.State != IndexState.Hidden)
                        .Select(state => state.UrlPath)
                        .FirstOrDefault()))
            .Take(request.MaximumItemCount)
            .ToListAsync(cancellationToken);
    }
}
