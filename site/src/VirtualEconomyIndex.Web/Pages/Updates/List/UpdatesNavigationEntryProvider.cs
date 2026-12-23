using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Updates.List;

/// <summary>The footer entry of the Counter-Strike 2 updates.</summary>
public sealed class UpdatesNavigationEntryProvider : INavigationEntryProvider
{
    /// <summary>The order in the footer column of the game, after the movers.</summary>
    public const int FooterOrder = 32;

    private const string GameSlug = "cs2";

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<NavigationEntry> entries =
        [
            new NavigationEntry(NavigationArea.Footer, "Updates", typeof(UpdatesNavigationEntryProvider), UpdatePaths.List(GameSlug), FooterOrder, GameHubPaths.Hub(GameSlug)),
        ];
        return ValueTask.FromResult(entries);
    }
}
