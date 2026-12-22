using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Movers.List;

/// <summary>The footer entries "Price gainers" and "Price losers" (navigation table of <c>docs/tasks/WEB-pages.md</c>).</summary>
public sealed class MoversNavigationEntryProvider : INavigationEntryProvider
{
    /// <summary>The order of the gainers entry inside its footer column.</summary>
    public const int GainersOrder = 30;

    /// <summary>The order of the losers entry inside its footer column.</summary>
    public const int LosersOrder = 31;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        const string GameSlug = "cs2";
        IReadOnlyList<NavigationEntry> entries =
        [
            new NavigationEntry(NavigationArea.Footer, "FooterGainers", typeof(MoversNavigationEntryProvider), MoversPaths.Gainers(GameSlug), GainersOrder, MoversPaths.FooterGameHub),
            new NavigationEntry(NavigationArea.Footer, "FooterLosers", typeof(MoversNavigationEntryProvider), MoversPaths.Losers(GameSlug), LosersOrder, MoversPaths.FooterGameHub),
        ];
        return ValueTask.FromResult(entries);
    }
}
