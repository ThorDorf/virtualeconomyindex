using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Containers.List;

/// <summary>The entry "Cases" of the pages of Counter-Strike 2 (navigation table of <c>docs/tasks/WEB-pages.md</c>).</summary>
public sealed class CasesNavigationEntryProvider : INavigationEntryProvider
{
    private const string GameSlug = "cs2";

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        var path = GameHubPaths.Cases(GameSlug);
        IReadOnlyList<NavigationEntry> entries =
        [
            new NavigationEntry(NavigationArea.Game, "Cases", typeof(CasesNavigationEntryProvider), path, 20, GameHubPaths.Hub(GameSlug)),
        ];
        return ValueTask.FromResult(entries);
    }
}
