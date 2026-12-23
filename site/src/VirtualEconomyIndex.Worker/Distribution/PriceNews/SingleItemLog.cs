using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

internal sealed class SingleItemLog(VirtualEconomyIndexDbContext context) : ISingleItemLog
{
    public async Task<IReadOnlySet<string>> GetPathsSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken) =>
        (await context.Set<DistributionPost>().AsNoTracking()
            .Where(post => post.PostType == PriceNewsWriter.SingleItemType && post.CreatedAtUtc >= sinceUtc && post.TargetUrl != null)
            .Select(post => post.TargetUrl!)
            .ToListAsync(cancellationToken).ConfigureAwait(false))
        .Select(address => new Uri(address).AbsolutePath)
        .ToHashSet(StringComparer.Ordinal);
}
