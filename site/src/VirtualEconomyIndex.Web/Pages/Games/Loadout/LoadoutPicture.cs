using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>A skin as the page and its script show it.</summary>
public sealed record LoadoutPicture(string Slot, string Slug, string Weapon, string Name, string Exterior, int Cents, string Price, string Path, string? Picture)
{
    /// <summary>The width that is asked for; the picture fills a third of a computer and half of a phone.</summary>
    private const int PictureWidth = 512;

    public static LoadoutPicture Of(LoadoutOffer offer, IDisplayFormatter formatter, IItemImageUrlProvider images)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(images);
        return new LoadoutPicture(
            offer.Skin.Slot,
            offer.Skin.Slug,
            offer.Weapon,
            offer.Name,
            offer.Exterior,
            offer.Cents,
            formatter.FormatPrice(offer.Price),
            offer.PagePath,
            images.GetUrl(offer.ImageSourceUrl, PictureWidth));
    }
}
