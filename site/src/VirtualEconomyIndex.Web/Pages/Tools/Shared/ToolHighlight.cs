namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>A short answer: what was asked and the large number below it.</summary>
public sealed record ToolHighlight(string Label, string Value)
{
    /// <summary>The picture of the item the answer is about, when it is not the one of the card.</summary>
    public string? ImageKey { get; init; }
}
