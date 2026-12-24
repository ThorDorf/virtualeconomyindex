using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.SteamTradingCards;

/// <summary>The entry "Steam trading cards" of the footer.</summary>
public sealed class SteamTradingCardsNavigationEntryProvider : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int Order = 95;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
    [
        new NavigationEntry(NavigationArea.Footer, "FooterSteamTradingCards", typeof(SteamTradingCardsNavigationEntryProvider), SteamTradingCardsModel.PagePath, Order, ParentPath),
    ]);
}
