#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One statement: a range of the primary key of <c>reference_price_daily</c>.</summary>
internal sealed class PurchaseHistoryQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IPurchaseHistoryQuery
{
    private const string CacheKeyPrefix = "PurchaseHistory";
    private const string DateKeyFormat = "yyyyMMdd";

    public async Task<IReadOnlyList<PurchaseHistoryDayReadModel>> GetAsync(short gameIdentifier, int variantIdentifier, DateOnly fromDate, CancellationToken cancellationToken) =>
        await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{variantIdentifier}:{fromDate.ToString(DateKeyFormat, CultureInfo.InvariantCulture)}"),
            QueryCachePolicyNames.ItemPage,
            [CacheTags.Prices(gameIdentifier)],
            token => ReadAsync(variantIdentifier, fromDate, token),
            cancellationToken) ?? [];

    private async Task<List<PurchaseHistoryDayReadModel>?> ReadAsync(int variantIdentifier, DateOnly fromDate, CancellationToken cancellationToken)
    {
        // The provider cannot read a DATE column into DateOnly in a projection, so the date arrives as three numbers.
        var rows = await context.Set<ReferencePriceDaily>()
            .AsNoTracking()
            .Where(row => row.VariantIdentifier == variantIdentifier && row.PriceDate >= fromDate && row.ClosePrice > 0m)
            .OrderBy(row => row.PriceDate)
            .Select(row => new { row.PriceDate.Year, row.PriceDate.Month, row.PriceDate.Day, Close = row.ClosePrice!.Value, row.HistoryBasis })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new PurchaseHistoryDayReadModel(new DateOnly(row.Year, row.Month, row.Day), row.Close, row.HistoryBasis == HistoryBasis.Backcast))
            .ToList();
    }
}
