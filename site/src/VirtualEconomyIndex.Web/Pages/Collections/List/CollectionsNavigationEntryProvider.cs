using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Collections.List;

/// <summary>The footer entry "Collections" (navigation table of <c>docs/tasks/WEB-pages.md</c>).</summary>
public sealed class CollectionsNavigationEntryProvider : INavigationEntryProvider
{
    private const string GameSlug = "cs2";

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<NavigationEntry> entries =
        [
            new NavigationEntry(NavigationArea.Footer, "Collections", typeof(CollectionsNavigationEntryProvider), GameHubPaths.Collections(GameSlug), 29, GameHubPaths.Hub(GameSlug)),
        ];
        return ValueTask.FromResult(entries);
    }
}
