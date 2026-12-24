namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The picture of an item, cut to the object in it.</summary>
/// <param name="ImageKey">The image key of the item.</param>
/// <param name="ViewBox">The part of the picture that holds the object.</param>
/// <param name="Size">The width of the picture file: 64, 128, 256 or 512.</param>
public sealed record HigherOrLowerPicture(string? ImageKey, string ViewBox, int Size);
