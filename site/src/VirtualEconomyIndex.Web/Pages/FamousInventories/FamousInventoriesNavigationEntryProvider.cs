using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary>The entry of the footer, next to "My Steam items".</summary>
public sealed class FamousInventoriesNavigationEntryProvider : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int Order = 91;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
        [new NavigationEntry(NavigationArea.Footer, "FooterFamousInventories", typeof(FamousInventoriesNavigationEntryProvider), FamousInventoriesPaths.Page, Order, ParentPath)]);
}
