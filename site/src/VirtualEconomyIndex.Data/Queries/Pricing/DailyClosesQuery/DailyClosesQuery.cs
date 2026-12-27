#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One statement on the primary key.</summary>
internal sealed class DailyClosesQuery(VirtualEconomyIndexDbContext context) : IDailyClosesQuery
{
    public async Task<IReadOnlyList<DailyCloseReadModel>> GetAsync(
        IReadOnlyCollection<int> variantIdentifiers,
        DateOnly firstDate,
        DateOnly lastDate,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);

        // The provider cannot read a DATE column into DateOnly in a projection, so the date arrives as three numbers.
        var rows = await context.Set<ReferencePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier)
                && daily.PriceDate >= firstDate
                && daily.PriceDate <= lastDate
                && daily.ClosePrice > 0)
            .OrderBy(daily => daily.VariantIdentifier)
            .ThenBy(daily => daily.PriceDate)
            .Select(daily => new { daily.VariantIdentifier, daily.PriceDate.Year, daily.PriceDate.Month, daily.PriceDate.Day, Price = daily.ClosePrice!.Value })
            .ToListAsync(cancellationToken);
        return [.. rows.Select(row => new DailyCloseReadModel(row.VariantIdentifier, new DateOnly(row.Year, row.Month, row.Day), row.Price))];
    }
}
