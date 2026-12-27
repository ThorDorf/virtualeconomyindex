namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>Items that stand together.</summary>
/// <param name="Anchor">In the order of names the identifier of the heading, such as <c>letter-a</c>; otherwise null.</param>
/// <param name="Text">The letter, or null.</param>
/// <param name="Rows">The items of the group on this page.</param>
public sealed record AllItemsGroup(string? Anchor, string? Text, IReadOnlyList<AllItemsRow> Rows);
