using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.List;

/// <summary>The header and footer entry "Marketplaces" (navigation table of <c>docs/tasks/WEB-pages.md</c>).</summary>
public sealed class MarketplacesNavigationEntryProvider : INavigationEntryProvider
{
    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        const string Path = MarketplaceProfileModel.MarketplaceListPath;
        IReadOnlyList<NavigationEntry> entries =
        [
            new NavigationEntry(NavigationArea.Header, "Marketplaces", typeof(MarketplacesNavigationEntryProvider), Path, 30, null) { Icon = IconNames.Scale },
            new NavigationEntry(NavigationArea.Footer, "Marketplaces", typeof(MarketplacesNavigationEntryProvider), Path, 30, "/indexes/"),
        ];
        return ValueTask.FromResult(entries);
    }
}
