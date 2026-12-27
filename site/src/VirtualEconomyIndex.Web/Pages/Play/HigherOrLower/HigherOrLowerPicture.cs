namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The picture of an item, cut to the object in it.</summary>
/// <param name="ImageKey">The image key of the item.</param>
/// <param name="ViewBox">The part of the picture that holds the object.</param>
/// <param name="Size">The width of the picture file: 64, 128, 256 or 512.</param>
/// <param name="HasBackground">Whether the object stands on a background of its own; such a picture is shown as a card.</param>
public sealed record HigherOrLowerPicture(string? ImageKey, string ViewBox, int Size, bool HasBackground = false);
