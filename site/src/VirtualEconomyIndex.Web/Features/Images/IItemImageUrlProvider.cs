namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>Builds every item image address, so the image source is switched by configuration alone.</summary>
public interface IItemImageUrlProvider
{
    ItemImageMode Mode { get; }

    /// <summary>
    /// The address of the image, or <c>null</c> when the key is empty, the mode is <see cref="ItemImageMode.Placeholder"/>
    /// or <paramref name="widthPixels"/> is not one of the configured sizes. The key is the stored picture address
    /// (<c>items.image_source_url</c>) or the part of a Steam address after <c>/economy/image/</c>; an address on another host gives <c>null</c>.
    /// </summary>
    string? GetUrl(string? imageKey, int widthPixels, ItemImageFormat format = ItemImageFormat.Default);

    /// <summary>Whether there is a picture to show; without one a part prints the name larger instead, never an empty box.</summary>
    bool HasPicture(string? imageKey) => GetUrl(imageKey, 256) is not null;

    /// <summary>All sizes of the picture of a real trading card for the <c>srcset</c> attribute, each with its width; null for any other picture.</summary>
    string? GetCardSourceSet(string? imageKey) => null;

    /// <summary>
    /// The same for any item known to be a trading card. The address alone does not tell for every card game, because boxes lie at the same host as cards.
    /// </summary>
    string? GetTradingCardSourceSet(string? imageKey) => GetCardSourceSet(imageKey);

    /// <summary>Whether the picture is a small one drawn in pixels, which is enlarged without blur.</summary>
    bool IsPixelPicture(string? imageKey) => false;

    /// <summary>Whether the picture is a small painted one, which would blur when it is enlarged to the size of a stage.</summary>
    bool IsSmallPicture(string? imageKey) => false;
}
