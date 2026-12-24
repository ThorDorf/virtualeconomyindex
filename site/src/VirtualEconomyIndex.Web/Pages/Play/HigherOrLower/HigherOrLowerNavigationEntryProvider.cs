using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Play.Overview;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The entry "Play" of the bar inside a game, which leads to the round of that game, and "Higher or lower" of the footer.</summary>
public sealed partial class HigherOrLowerNavigationEntryProvider(HigherOrLowerGames games, ILogger<HigherOrLowerNavigationEntryProvider> logger) : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int Order = 90;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
    [
        new NavigationEntry(NavigationArea.Footer, "FooterHigherOrLower", typeof(HigherOrLowerNavigationEntryProvider), HigherOrLowerPaths.Default, Order, ParentPath),
        .. (await GetPlayableAsync(cancellationToken)).Select(game => new NavigationEntry(
            NavigationArea.Game,
            "HeaderPlay",
            typeof(HigherOrLowerNavigationEntryProvider),
            game.Path,
            Order,
            GameHubPaths.Hub(game.GameSlug)) { InPlaceOf = PlayOverviewModel.PagePath }),
    ];

    /// <summary>None when the prices cannot be read: the bar of a game then has no "Play".</summary>
    private async Task<IReadOnlyList<HigherOrLowerPlayableGame>> GetPlayableAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await games.GetPlayableAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogReadFailed(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The games that can be played could not be read; the bar links to the round of the first game.")]
    private partial void LogReadFailed(Exception exception);
}
