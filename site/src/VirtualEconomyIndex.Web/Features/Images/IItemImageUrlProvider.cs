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
}
