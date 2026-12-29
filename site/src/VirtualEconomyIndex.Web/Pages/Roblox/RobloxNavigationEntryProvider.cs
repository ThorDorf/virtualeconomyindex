using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>The entry "Roblox" of the footer.</summary>
public sealed class RobloxNavigationEntryProvider : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int Order = 94;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
    [
        new NavigationEntry(NavigationArea.Footer, "FooterRoblox", typeof(RobloxNavigationEntryProvider), RobloxModel.PagePath, Order, ParentPath),
    ]);
}
