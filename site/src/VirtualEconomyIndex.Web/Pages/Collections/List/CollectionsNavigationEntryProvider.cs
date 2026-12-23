using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Collections.List;

/// <summary>The entry "Collections" of the pages of Counter-Strike 2 (navigation table of <c>docs/tasks/WEB-pages.md</c>).</summary>
public sealed class CollectionsNavigationEntryProvider : INavigationEntryProvider
{
    private const string GameSlug = "cs2";

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<NavigationEntry> entries =
        [
            new NavigationEntry(NavigationArea.Game, "Collections", typeof(CollectionsNavigationEntryProvider), GameHubPaths.Collections(GameSlug), 29, GameHubPaths.Hub(GameSlug)),
        ];
        return ValueTask.FromResult(entries);
    }
}
