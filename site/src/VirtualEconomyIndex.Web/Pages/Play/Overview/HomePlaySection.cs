using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Play.Overview;

/// <summary>The games to play at the foot of the home page, each with the items of its first question of today.</summary>
public sealed class HomePlaySection(PlayTiles playTiles) : IPageSection<HomePageContext>
{
    /// <summary>Below the moves of the week.</summary>
    public int Order => 600;

    public string PartialPath => "~/Pages/Play/Overview/_HomePlay.cshtml";

    public async ValueTask<object?> BuildModelAsync(HomePageContext context, CancellationToken cancellationToken) =>
        await playTiles.GetAsync(cancellationToken) is { Count: > 0 } tiles ? tiles : null;
}
