using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Site;
#pragma warning restore IDE0130

internal sealed class ServedPathsQuery(VirtualEconomyIndexDbContext context) : IServedPathsQuery
{
    public async Task<IReadOnlyList<string>> GetAsync(CancellationToken cancellationToken) =>
        await context.Set<PageIndexState>()
            .AsNoTracking()
            .Where(state => state.State != IndexState.Hidden
                && (state.PageType == PageType.Item
                    || state.PageType == PageType.Container
                    || state.PageType == PageType.Collection
                    || state.PageType == PageType.Index))
            .Select(state => state.UrlPath)
            .ToListAsync(cancellationToken);
}
