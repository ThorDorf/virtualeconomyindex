using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.IndexStates;

public sealed class PageIndexStateResolver(IPageIndexStateQuery pageIndexStateQuery) : IPageIndexStateResolver
{
    public async Task<IndexState> ResolveAsync(string urlPath, CancellationToken cancellationToken)
    {
        var readModel = await pageIndexStateQuery.GetAsync(urlPath, cancellationToken);
        return readModel?.State ?? IndexState.Hidden;
    }
}
