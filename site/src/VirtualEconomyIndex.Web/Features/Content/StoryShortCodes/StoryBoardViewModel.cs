namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>Things beside each other, each on its own colour with one number, and what the numbers are when the text does not say it.</summary>
public sealed record StoryBoardViewModel(IReadOnlyList<StoryBoardEntry> Entries, string? Note) : IArticleOpening;

public sealed record StoryBoardEntry(string Name, string? ImageKey, int? Tint, string Number, string? Url)
{
    public static StoryBoardEntry Of(StoryPanel panel)
    {
        ArgumentNullException.ThrowIfNull(panel);
        return new StoryBoardEntry(panel.Kind is null ? panel.Label : panel.Label + ", " + panel.Kind, panel.ImageKey, panel.Tint, panel.Number, panel.Url);
    }
}
