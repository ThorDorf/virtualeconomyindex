using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>The entry "What moved" of the bar and "What moved today" of the footer, beside the price game: both are about every game, not one.</summary>
public sealed class MoversOverviewNavigationEntryProvider : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int HeaderOrder = 45;
    private const int Order = 89;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
        [
            new NavigationEntry(NavigationArea.Header, "HeaderMoversOverview", typeof(MoversOverviewNavigationEntryProvider), MoversOverviewModel.PagePath, HeaderOrder, null),
            new NavigationEntry(
                NavigationArea.Footer,
                "FooterMoversOverview",
                typeof(MoversOverviewNavigationEntryProvider),
                MoversOverviewModel.PagePath,
                Order,
                ParentPath),
        ]);
}
