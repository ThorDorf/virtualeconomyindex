using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The entry "Play" of the bar and "Higher or lower" of the footer.</summary>
public sealed class HigherOrLowerNavigationEntryProvider : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int HeaderOrder = 70;
    private const int Order = 90;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
        [
            new NavigationEntry(NavigationArea.Header, "HeaderPlay", typeof(HigherOrLowerNavigationEntryProvider), HigherOrLowerPaths.Default, HeaderOrder, null),
            new NavigationEntry(
                NavigationArea.Footer,
                "FooterHigherOrLower",
                typeof(HigherOrLowerNavigationEntryProvider),
                HigherOrLowerPaths.Default,
                Order,
                ParentPath),
        ]);
}
