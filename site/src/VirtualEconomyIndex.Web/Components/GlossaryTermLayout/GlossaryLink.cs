namespace VirtualEconomyIndex.Web.Components.GlossaryTermLayout;

/// <summary>One link to a term or to a page where it can be seen.</summary>
/// <param name="Text">The name.</param>
/// <param name="Url">The address.</param>
/// <param name="ImageKey">The picture of the term; null leaves it out.</param>
/// <param name="Tint">The colour of the ground below the picture, 0 to 11.</param>
public sealed record GlossaryLink(string Text, string Url, string? ImageKey = null, int? Tint = null);
