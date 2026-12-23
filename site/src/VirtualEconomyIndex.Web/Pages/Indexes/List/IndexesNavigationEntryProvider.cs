using System.Data.Common;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Indexes.List;

/// <summary>
/// The header and footer entry "Indexes" (navigation table of <c>docs/tasks/WEB-pages.md</c>). The header has it once an
/// index has a value; the footer always, because it is the heading of a column.
/// </summary>
public sealed class IndexesNavigationEntryProvider(IIndexListQuery indexListQuery) : INavigationEntryProvider
{
    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        var footer = new NavigationEntry(NavigationArea.Footer, "Indexes", typeof(IndexesNavigationEntryProvider), "/indexes/", 40, "/indexes/");
        return await HasValueAsync(cancellationToken)
            ? [new NavigationEntry(NavigationArea.Header, "Indexes", typeof(IndexesNavigationEntryProvider), "/indexes/", 40, null), footer]
            : [footer];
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
