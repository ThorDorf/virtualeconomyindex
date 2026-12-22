using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Components.ItemCard;

/// <summary>A card of one item: picture, name, price and change (design document section 4.4). The name is its only link.</summary>
public sealed class ItemCardViewComponent(IStringLocalizer<ItemCardViewComponent> localizer, IItemPictureColour pictureColour) : ViewComponent
{
    private const string ColourTokenPrefix = "--color-";

    /// <summary>Builds the card.</summary>
    /// <param name="name">The item name.</param>
    /// <param name="url">The address of the item page.</param>
    /// <param name="imageKey">The image key of the catalogue; null or empty prints the placeholder.</param>
    /// <param name="price">The price in United States dollars; null prints the missing value.</param>
    /// <param name="changePercent">The change in percent; null prints none.</param>
    /// <param name="changeWindow">The window of the change, read out to screen readers; null means 7 days.</param>
    /// <param name="grade">The rarity grade that colours the edge, or null.</param>
    /// <param name="note">One short line below the price for a comparison that is not a change over time, or null.</param>
    public IViewComponentResult Invoke(
        string name,
        string url,
        string? imageKey,
        decimal? price,
        decimal? changePercent = null,
        string? changeWindow = null,
        RarityGrade? grade = null,
        string? note = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        return View("/Components/ItemCard/Default.cshtml", new ItemCardViewModel(
            name,
            url,
            imageKey,
            price,
            changePercent,
            changeWindow ?? localizer["DefaultChangeWindow"].Value,
            grade is { } known ? "item-card--" + RarityTokens.GetColourToken(known)[ColourTokenPrefix.Length..] : null,
            ItemTintColour.AttributeValue(pictureColour.GetHueStep(imageKey)),
            note));
    }
}
