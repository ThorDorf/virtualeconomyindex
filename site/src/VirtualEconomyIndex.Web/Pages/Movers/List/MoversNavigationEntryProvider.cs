using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Pages.Movers.List;

/// <summary>
/// The footer entries "Price gainers" and "Price losers" (navigation table of <c>docs/tasks/WEB-pages.md</c>), each only
/// when its page is served. When the database cannot be read there are none, so that legal and error pages still render.
/// </summary>
public sealed partial class MoversNavigationEntryProvider(
    IPageIndexStateResolver indexStates,
    ILogger<MoversNavigationEntryProvider> logger) : INavigationEntryProvider
{
    /// <summary>The order of the gainers entry inside its footer column.</summary>
    public const int GainersOrder = 30;

    /// <summary>The order of the losers entry inside its footer column.</summary>
    public const int LosersOrder = 31;

    private const string GameSlug = "cs2";

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        var entries = new List<NavigationEntry>();
        try
        {
            await AddIfServedAsync("FooterGainers", MoversPaths.Gainers(GameSlug), GainersOrder);
            await AddIfServedAsync("FooterLosers", MoversPaths.Losers(GameSlug), LosersOrder);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogReadFailed(exception);
            return [];
        }

        return entries;

        async Task AddIfServedAsync(string key, string path, int order)
        {
            if (await indexStates.ResolveAsync(path, cancellationToken) != IndexState.Hidden)
            {
                entries.Add(new NavigationEntry(NavigationArea.Footer, key, typeof(MoversNavigationEntryProvider), path, order, MoversPaths.FooterGameHub));
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The index states of the movers pages could not be read; the footer does not link them.")]
    private partial void LogReadFailed(Exception exception);
}
