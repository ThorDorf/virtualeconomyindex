using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>The tile that leads from the start page of the game to the loadouts, in its row of other pages (<see cref="GameHubMoreBuilder"/>).</summary>
public sealed class LoadoutSection(LoadoutReader reader, IOptions<LoadoutOptions> options, IStringLocalizer<LoadoutModel> text) : IPageSection<GameHubContext>
{
    /// <summary>Before the lists within a budget.</summary>
    public int Order => 440;

    public string PartialPath => "~/Pages/ItemPriceBrackets/_ItemPriceBrackets.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var settings = options.Value;
        if (context.Hub.Game.Slug != settings.GameSlug || await reader.GetAsync(cancellationToken) is not { } sets)
        {
            return null;
        }

        var colour = settings.DefaultColour;
        var best = sets.Picks[colour][settings.Budgets.IndexOf(settings.DefaultBudget)]
            .OfType<int>()
            .Select(position => sets.Offers[position])
            .MaxBy(offer => offer.Cents);
        return best is null
            ? null
            : new List<ItemGraphTileContent> { new(text["TileName"].Value, LoadoutPaths.Of(settings.GameSlug, colour), best.ImageSourceUrl) };
    }
}
