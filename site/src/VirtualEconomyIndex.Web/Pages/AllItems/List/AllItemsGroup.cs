namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>Items that stand under one heading: a letter, or a step of ten in price.</summary>
/// <param name="Anchor">The identifier of the heading, such as <c>letter-a</c> or <c>price-3</c>.</param>
/// <param name="Text">The heading, which is also the text of the link to it.</param>
/// <param name="Tiles">The items of the group on this page.</param>
public sealed record AllItemsGroup(string Anchor, string Text, IReadOnlyList<AllItemsTile> Tiles);
