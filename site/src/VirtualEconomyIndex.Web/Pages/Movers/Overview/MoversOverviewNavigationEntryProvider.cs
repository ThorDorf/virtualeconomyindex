using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>The footer entry "What moved today", beside the price game: both are about every game, not one.</summary>
public sealed class MoversOverviewNavigationEntryProvider : INavigationEntryProvider
{
    private const string ParentPath = "/learn/";
    private const int Order = 89;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
        [
            new NavigationEntry(
                NavigationArea.Footer,
                "FooterMoversOverview",
                typeof(MoversOverviewNavigationEntryProvider),
                MoversOverviewModel.PagePath,
                Order,
                ParentPath),
        ]);
}
