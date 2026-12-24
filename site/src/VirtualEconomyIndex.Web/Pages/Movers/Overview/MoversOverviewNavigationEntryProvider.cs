using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>The entry "What moved" of the bar and "What moved today" of the footer, beside the price game: both are about every game, not one.</summary>
public sealed class MoversOverviewNavigationEntryProvider : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int HeaderOrder = 20;
    private const int Order = 89;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
        [
            new NavigationEntry(NavigationArea.Header, "HeaderMoversOverview", typeof(MoversOverviewNavigationEntryProvider), MoversOverviewModel.PagePath, HeaderOrder, null) { Icon = IconNames.TrendingUp },
            new NavigationEntry(
                NavigationArea.Footer,
                "FooterMoversOverview",
                typeof(MoversOverviewNavigationEntryProvider),
                MoversOverviewModel.PagePath,
                Order,
                ParentPath),
        ]);
}
