using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.PrimeSets;

/// <summary>The page among the other pages of Warframe on its start page.</summary>
public sealed class PrimeSetGameSection(PrimeSetPrices prices, IOptions<PrimeSetOptions> options, IStringLocalizer<WhenToSellPrimeSetModel> text) : IPageSection<GameHubContext>
{
    public int Order => 449;

    /// <summary>Never drawn: the start page moves a list of pages into its row of other pages.</summary>
    public string PartialPath => "~/Pages/ItemPriceBrackets/_ItemPriceBrackets.cshtml";

    public ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Hub.Game.Slug != WhenToSellPrimeSetModel.GameSlug)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var picture = prices.Vaulted.FirstOrDefault(set => set.Slug == options.Value.OpeningSet)?.Picture ?? prices.Vaulted[0].Picture;
        return ValueTask.FromResult<object?>(new List<ItemGraphTileContent>
        {
            new(text["LinkText"].Value, WhenToSellPrimeSetModel.Path, options.Value.PictureAddress + picture),
        });
    }
}
