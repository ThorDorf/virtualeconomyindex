using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Components.ItemCard;

/// <summary>A card of one item: picture, name, price and change (design document section 4.4). The name is its only link; without an address it is plain text.</summary>
public sealed class ItemCardViewComponent(IStringLocalizer<ItemCardViewComponent> localizer, IItemPictureColour pictureColour, IItemImageUrlProvider imageUrls) : ViewComponent
{
    private const string ColourTokenPrefix = "--color-";

    /// <summary>Builds the card.</summary>
    /// <param name="name">The item name.</param>
    /// <param name="url">The address of the item page; null when the item has no page.</param>
    /// <param name="imageKey">The image key of the catalogue; null or empty prints a card without a picture.</param>
    /// <param name="price">The price in United States dollars; null prints the missing value.</param>
    /// <param name="changePercent">The change in percent; null prints none.</param>
    /// <param name="changeWindow">The window of the change, read out to screen readers; null means 7 days.</param>
    /// <param name="grade">The rarity grade that colours the edge, or null.</param>
    /// <param name="tint">The background colour, hue step 0 to 11; null takes the colour of the picture.</param>
    /// <param name="note">One quiet line below the price, such as "2.56% chance", or null.</param>
    /// <param name="watchPath">What the star of the card watches when the card shows one version but links to the item; <see cref="ItemGridEntry.NotWatchable"/> for no star.</param>
    /// <param name="currencyCode">The own currency of the game on a page with several games; null means the currency of the page.</param>
    public IViewComponentResult Invoke(
        string name,
        string? url,
        string? imageKey,
        decimal? price,
        decimal? changePercent = null,
        string? changeWindow = null,
        RarityGrade? grade = null,
        int? tint = null,
        string? note = null,
        string? watchPath = null,
        string? currencyCode = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        // A picture that has no address leaves no room behind: the name takes its place, on a colour of its own.
        var hasPicture = imageUrls.HasPicture(imageKey);

        return View("/Components/ItemCard/Default.cshtml", new ItemCardViewModel(
            name,

            // A tag helper passes a null text on as an empty one, here and below.
            string.IsNullOrEmpty(url) ? null : url,
            hasPicture ? imageKey : null,
            price,
            changePercent,
            string.IsNullOrEmpty(changeWindow) ? localizer["DefaultChangeWindow"].Value : changeWindow,
            grade is { } known ? "item-card--" + RarityTokens.GetColourToken(known)[ColourTokenPrefix.Length..] : null,
            ItemTintColour.AttributeValue(tint ?? (hasPicture ? pictureColour.GetHueStep(imageKey) : ItemTintColour.OfName(name))),
            string.IsNullOrEmpty(note) ? null : note,
            string.IsNullOrEmpty(watchPath) ? null : watchPath,
            string.IsNullOrEmpty(currencyCode) ? null : currencyCode));
    }
}
