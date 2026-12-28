namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>A short answer: what was asked and the large number below it.</summary>
public sealed record ToolHighlight(string Label, string Value)
{
    /// <summary>The picture of the item the answer is about, when it is not the one of the card.</summary>
    public string? ImageKey { get; init; }

    /// <summary>For an amount that grew or shrank with an item: both amounts, and the item with the day.</summary>
    public (string Amounts, string Item)? Growth { get; init; }
}
