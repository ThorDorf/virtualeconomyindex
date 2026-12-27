using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.LastingFlips;

/// <summary>The first flips that held, on the page of the game, right below the most traded items.</summary>
public sealed class LastingFlipsSection(LastingFlipsBuilder builder) : IPageSection<GameHubContext>
{
    public int Order => 451;

    public string PartialPath => "~/Pages/Items/LastingFlips/_LastingFlips.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return await builder.BuildAsync(context.Hub.Game.Slug, isExcerpt: true, cancellationToken);
    }
}
