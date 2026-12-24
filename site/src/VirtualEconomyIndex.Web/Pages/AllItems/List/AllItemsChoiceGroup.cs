namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>Choices of which one is made: a kind, a price or a direction.</summary>
/// <param name="Heading">What is chosen.</param>
/// <param name="Choices">The choices that are always seen.</param>
/// <param name="MoreChoices">The choices behind "More".</param>
public sealed record AllItemsChoiceGroup(string Heading, IReadOnlyList<AllItemsChoice> Choices, IReadOnlyList<AllItemsChoice> MoreChoices);
