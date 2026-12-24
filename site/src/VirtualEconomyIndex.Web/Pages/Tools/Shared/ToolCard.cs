namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>One tool as a card: its address, title, one short sentence, colour and the picture of its item, or null for none.</summary>
public sealed record ToolCard(string Url, string Title, string Summary, int? Tint, string? ImageKey)
{
    /// <summary>The current answer of the tool, printed in place of the sentence; null for none.</summary>
    public ToolHighlight? Highlight { get; init; }
}
