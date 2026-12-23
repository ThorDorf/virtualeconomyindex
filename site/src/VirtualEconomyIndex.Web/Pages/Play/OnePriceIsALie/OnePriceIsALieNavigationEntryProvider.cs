using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;

/// <summary>The entry "One price is a lie" of the footer, next to "Higher or lower".</summary>
public sealed class OnePriceIsALieNavigationEntryProvider : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int Order = 92;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
    [
        new NavigationEntry(NavigationArea.Footer, "FooterOnePriceIsALie", typeof(OnePriceIsALieNavigationEntryProvider), OnePriceIsALieModel.PagePath, Order, ParentPath),
    ]);
}
