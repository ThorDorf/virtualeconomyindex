namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>Builds every item image address, so the image source is switched by configuration alone.</summary>
public interface IItemImageUrlProvider
{
    ItemImageMode Mode { get; }

    /// <summary>
    /// The address of the image, or <c>null</c> when the key is empty, the mode is <see cref="ItemImageMode.Placeholder"/>
    /// or <paramref name="widthPixels"/> is not one of the configured sizes. The key is the catalogue's <c>icon_url</c> value.
    /// </summary>
    string? GetUrl(string? imageKey, int widthPixels, ItemImageFormat format = ItemImageFormat.Default);
}
