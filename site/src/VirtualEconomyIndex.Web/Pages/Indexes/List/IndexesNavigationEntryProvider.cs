using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Indexes.List;

/// <summary>The header and footer entry "Indexes" (navigation table of <c>docs/tasks/WEB-pages.md</c>).</summary>
public sealed class IndexesNavigationEntryProvider : INavigationEntryProvider
{
    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<NavigationEntry> entries =
        [
            new NavigationEntry(NavigationArea.Header, "Indexes", typeof(IndexesNavigationEntryProvider), "/indexes/", 40, null),
            new NavigationEntry(NavigationArea.Footer, "Indexes", typeof(IndexesNavigationEntryProvider), "/indexes/", 40, "/indexes/"),
        ];
        return ValueTask.FromResult(entries);
    }
}
