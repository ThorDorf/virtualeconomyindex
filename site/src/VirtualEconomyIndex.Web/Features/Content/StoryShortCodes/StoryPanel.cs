namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>One thing shown large on its own colour: the picture, one line of words and one number.</summary>
/// <param name="ImageKey">The real picture; null leaves the words and the number alone.</param>
/// <param name="Tint">The colour of the ground, hue step 0 to 11.</param>
/// <param name="Label">What it is.</param>
/// <param name="Kind">The quieter line below the label, such as "Huntsman Knife, Factory New".</param>
/// <param name="Number">The number as printed.</param>
/// <param name="Url">The page about it.</param>
public sealed record StoryPanel(string? ImageKey, int? Tint, string Label, string? Kind, string Number, string? Url);

/// <summary>One panel, or two that are compared: beside each other, on a phone one above the other.</summary>
public sealed record StoryPanelsViewModel(IReadOnlyList<StoryPanel> Panels) : IArticleOpening;

/// <summary>
/// A block that opens an article by itself when it is the first thing in the text: the page then prints only its title above
/// it, without the stage of the related item.
/// </summary>
public interface IArticleOpening;
