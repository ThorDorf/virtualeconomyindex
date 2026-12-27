using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Pages.Play.Overview;

/// <summary>The entry "Play" of the bar outside a game. In a game its place is taken by the round of that game.</summary>
public sealed class PlayOverviewNavigationEntryProvider : INavigationEntryProvider
{
    private const int HeaderOrder = 50;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
    [
        new NavigationEntry(NavigationArea.Header, "HeaderPlay", typeof(PlayOverviewNavigationEntryProvider), PlayOverviewModel.PagePath, HeaderOrder, null) { Icon = IconNames.Gamepad },
    ]);
}
