using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Play.ThisOrThat;

/// <summary>The entry "This or that" of the footer, next to "Higher or lower".</summary>
public sealed class ThisOrThatNavigationEntryProvider : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int Order = 91;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
    [
        new NavigationEntry(NavigationArea.Footer, "FooterThisOrThat", typeof(ThisOrThatNavigationEntryProvider), ThisOrThatModel.PagePath, Order, ParentPath),
    ]);
}
