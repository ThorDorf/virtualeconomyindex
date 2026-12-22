using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The footer entry of the game, in the "Learn" column, which is shown before the hub of the game exists.</summary>
public sealed class HigherOrLowerNavigationEntryProvider : INavigationEntryProvider
{
    private const string ParentPath = "/learn/";
    private const int Order = 90;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
        [
            new NavigationEntry(
                NavigationArea.Footer,
                "FooterHigherOrLower",
                typeof(HigherOrLowerNavigationEntryProvider),
                HigherOrLowerModel.PagePath,
                Order,
                ParentPath),
        ]);
}
