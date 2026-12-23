using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.Outfit;

/// <summary>"Dress a hero" on the hub: whole sets, what they cost together and where each part is cheapest; left out while no set is complete.</summary>
public sealed class HeroOutfitSection(
    IHeroOutfitQuery outfitQuery,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    IOptions<HeroOutfitOptions> options) : IPageSection<GameHubContext>
{
    /// <summary>The place of the kit, which is on another game.</summary>
    public int Order => 110;

    public string PartialPath => "~/Pages/Games/Outfit/_HeroOutfits.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var gameSlug = context.Hub.Game.Slug;
        var outfits = (await outfitQuery.GetAsync(gameSlug, options.Value.MinimumParts, options.Value.MaximumTotalToWholeSet, cancellationToken))
            .DistinctBy(outfit => outfit.Hero)
            .Take(options.Value.MaximumOutfits)
            .Select(outfit => new HeroOutfitModel(
                outfit.Hero,
                outfit.SetName,
                formatter.FormatPrice(outfit.TotalPrice),
                [.. outfit.Parts.Select(part => ToPart(part, gameSlug))],
                outfit.WholeSet is { } wholeSet ? ToPart(wholeSet, gameSlug) : null))
            .ToList();
        return outfits.Count == 0 ? null : new HeroOutfitsModel(outfits);
    }

    private HeroOutfitPart ToPart(HeroOutfitPartReadModel part, string gameSlug) => new(
        part.Name,
        part.PagePath,
        part.ImageSourceUrl,
        formatter.FormatPrice(part.LowestPrice),
        part.MarketplaceName,
        ItemTintColour.AttributeValue(pictureColour.GetHueStep(part.ImageSourceUrl, gameSlug)));
}
