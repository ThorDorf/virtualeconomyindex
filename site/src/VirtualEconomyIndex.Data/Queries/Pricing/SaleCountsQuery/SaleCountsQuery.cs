#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One statement each, the sales over their primary key. Not cached: the callers keep what they make of it.</summary>
internal sealed class SaleCountsQuery(VirtualEconomyIndexDbContext context) : ISaleCountsQuery
{
    public async Task<IReadOnlyDictionary<int, decimal>> GetPricesAsync(
        string gameSlug,
        decimal minimumPrice,
        int minimumMarketplaceCount,
        int maximumCount,
        DateTime? calculatedSinceUtc,
        int? maximumNameLength,
        CancellationToken cancellationToken) =>
        await (
                from item in context.Set<Item>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                join price in context.Set<ReferencePrice>().AsNoTracking() on item.DefaultVariantIdentifier equals (int?)price.VariantIdentifier
                where game.Slug == gameSlug
                    && item.ImageSourceUrl != null
                    && item.ImageSourceUrl != string.Empty
                    && price.Price != null
                    && price.Price >= minimumPrice
                    && price.MarketplaceCount >= minimumMarketplaceCount
                    && (calculatedSinceUtc == null || price.CalculatedAtUtc >= calculatedSinceUtc)
                    && (maximumNameLength == null || item.Name.Length <= maximumNameLength)
                orderby price.ListedValue descending, price.VariantIdentifier
                select new { price.VariantIdentifier, price.Price })
            .Take(maximumCount)
            .ToDictionaryAsync(price => price.VariantIdentifier, price => price.Price!.Value, cancellationToken);

    public async Task<IReadOnlyDictionary<int, DateOnly>> GetNewestSaleDatesAsync(
        IReadOnlyCollection<int> variantIdentifiers,
        string sourceName,
        DateOnly oldest,
        CancellationToken cancellationToken)
    {
        // The Oracle provider cannot read a DATE column into DateOnly, so the day is read as a number such as 20261223.
        var newest = await context.Set<SourcePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier) && daily.SourceName == sourceName && daily.PriceDate >= oldest && daily.Volume > 0)
            .GroupBy(daily => daily.VariantIdentifier)
            .Select(variant => new
            {
                VariantIdentifier = variant.Key,
                Day = variant.Max(daily => (daily.PriceDate.Year * 10000) + (daily.PriceDate.Month * 100) + daily.PriceDate.Day),
            })
            .ToListAsync(cancellationToken);
        return newest.ToDictionary(
            variant => variant.VariantIdentifier,
            variant => DateOnly.ParseExact(variant.Day.ToString(CultureInfo.InvariantCulture), "yyyyMMdd", CultureInfo.InvariantCulture));
    }

    public async Task<IReadOnlyDictionary<int, int>> GetSaleCountsAsync(
        IReadOnlyCollection<int> variantIdentifiers,
        string sourceName,
        DateOnly first,
        DateOnly last,
        CancellationToken cancellationToken) =>
        await context.Set<SourcePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier) && daily.SourceName == sourceName && daily.PriceDate >= first && daily.PriceDate <= last && daily.Volume > 0)
            .GroupBy(daily => daily.VariantIdentifier)
            .Select(variant => new { VariantIdentifier = variant.Key, SaleCount = variant.Sum(daily => daily.Volume!.Value) })
            .ToDictionaryAsync(variant => variant.VariantIdentifier, variant => variant.SaleCount, cancellationToken);

    public async Task<IReadOnlyDictionary<int, SoldValueReadModel>> GetSoldValuesAsync(
        IReadOnlyCollection<int> variantIdentifiers,
        string sourceName,
        DateOnly first,
        DateOnly last,
        CancellationToken cancellationToken)
    {
        var sold = await context.Set<SourcePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier) && daily.SourceName == sourceName && daily.PriceDate >= first && daily.PriceDate <= last && daily.Volume > 0)
            .GroupBy(daily => daily.VariantIdentifier)
            .Select(variant => new
            {
                VariantIdentifier = variant.Key,
                Units = variant.Sum(daily => (decimal)daily.Volume!.Value),
                Value = variant.Sum(daily => daily.PriceAmount * daily.Volume!.Value),
            })
            .ToListAsync(cancellationToken);
        return sold.ToDictionary(variant => variant.VariantIdentifier, variant => new SoldValueReadModel(variant.Value / variant.Units, variant.Value));
    }
}
