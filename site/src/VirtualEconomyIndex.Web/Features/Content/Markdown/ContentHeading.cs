namespace VirtualEconomyIndex.Web.Features.Content.Markdown;

/// <summary>A heading of a Markdown body: its text, the <c>id</c> attribute in the block HTML, and its level.</summary>
public sealed record ContentHeading(string Text, string Identifier, int Level);
