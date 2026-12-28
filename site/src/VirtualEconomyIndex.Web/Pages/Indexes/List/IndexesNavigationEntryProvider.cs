using System.Data.Common;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Indexes.List;

/// <summary>
/// The header and footer entry "Indexes" (navigation table of <c>docs/tasks/WEB-pages.md</c>). The header has it once an
/// index has a value; until then the footer keeps the entry only as the heading of its column, without a link.
/// </summary>
public sealed class IndexesNavigationEntryProvider(IIndexListQuery indexListQuery) : INavigationEntryProvider
{
    private const int HeaderOrder = 25;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        var heading = new NavigationEntry(NavigationArea.Footer, "Indexes", typeof(IndexesNavigationEntryProvider), "/indexes/", 40, null);
        return await HasValueAsync(cancellationToken)
            ? [heading, heading with { ParentPath = heading.Path }, heading with { Area = NavigationArea.Header, Order = HeaderOrder }]
            : [heading];
    }

    /// <summary>A failed read says nothing about the indexes, so the entry stays.</summary>
    private async Task<bool> HasValueAsync(CancellationToken cancellationToken)
    {
        try
        {
            return (await indexListQuery.GetAsync(cancellationToken)).Indexes.Any(index => index.CurrentValue is not null);
        }
        catch (DbException)
        {
            return true;
        }
    }
}
