using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>The entry "My Steam items" of the footer, next to the games.</summary>
public sealed class MySteamItemsNavigationEntryProvider(IOptions<MySteamItemsOptions> options) : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int Order = 92;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(options.Value.IsListed
        ? [new NavigationEntry(NavigationArea.Footer, "FooterMySteamItems", typeof(MySteamItemsNavigationEntryProvider), MySteamItemsPaths.Page, Order, ParentPath)]
        : []);
}
