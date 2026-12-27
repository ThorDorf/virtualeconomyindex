namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>A link to a letter, on whichever page it begins.</summary>
/// <param name="Text">The letter.</param>
/// <param name="Url">Where it begins.</param>
/// <param name="IsCurrent">Whether a later page opens with it: the row then starts scrolled to it.</param>
public sealed record AllItemsJump(string Text, string Url, bool IsCurrent);
