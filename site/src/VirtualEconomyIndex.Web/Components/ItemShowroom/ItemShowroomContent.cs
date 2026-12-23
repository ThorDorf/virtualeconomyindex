using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Components.ItemShowroom;

/// <summary>Items that take turns on one stage.</summary>
/// <param name="Label">What the row below the stage chooses, for screen readers, such as "Party hats".</param>
/// <param name="Stages">One stage per item, each with a picture and an <see cref="StageContent.ActionUrl"/>; the first opens the page.</param>
/// <param name="Choices">The other pages like this one, below the row; null for none.</param>
/// <param name="ChoicesLabel">The accessible name of <paramref name="Choices"/>.</param>
public sealed record ItemShowroomContent(string Label, IReadOnlyList<StageContent> Stages, IReadOnlyList<ChoiceItem>? Choices = null, string? ChoicesLabel = null);
