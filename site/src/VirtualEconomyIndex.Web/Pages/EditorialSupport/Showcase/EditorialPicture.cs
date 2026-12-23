namespace VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

/// <summary>The picture of a text and the colour of the ground below it.</summary>
/// <param name="ImageKey">The picture address of an item or of one of our own drawings, or null without either.</param>
/// <param name="Tint">The background colour, 0 to 11, or null for the neutral ground.</param>
public sealed record EditorialPicture(string? ImageKey, int? Tint);
