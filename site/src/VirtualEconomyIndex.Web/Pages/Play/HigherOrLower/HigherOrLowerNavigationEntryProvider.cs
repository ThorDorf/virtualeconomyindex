using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The entry "Play" of the bar, which leads to the round of the game the visitor is in, and "Higher or lower" of the footer.</summary>
public sealed partial class HigherOrLowerNavigationEntryProvider(HigherOrLowerGames games, ILogger<HigherOrLowerNavigationEntryProvider> logger) : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int HeaderOrder = 50;
    private const int Order = 90;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
    [
        new NavigationEntry(NavigationArea.Header, "HeaderPlay", typeof(HigherOrLowerNavigationEntryProvider), HigherOrLowerPaths.Default, HeaderOrder, null) { Icon = IconNames.Gamepad },
        new NavigationEntry(NavigationArea.Footer, "FooterHigherOrLower", typeof(HigherOrLowerNavigationEntryProvider), HigherOrLowerPaths.Default, Order, ParentPath),
        .. (await GetPlayableAsync(cancellationToken)).Select(game => new NavigationEntry(
            NavigationArea.Game,
            "HeaderPlay",
            typeof(HigherOrLowerNavigationEntryProvider),
            game.Path,
            Order,
            GameHubPaths.Hub(game.GameSlug)) { InPlaceOf = HigherOrLowerPaths.Default }),
    ];

    /// <summary>None when the prices cannot be read: "Play" then leads to the round every visitor gets.</summary>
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
