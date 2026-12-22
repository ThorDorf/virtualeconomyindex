namespace VirtualEconomyIndex.Web.Components.ItemGrid;

/// <summary>What the item grid prints.</summary>
public sealed record ItemGridViewModel(IReadOnlyList<ItemGridEntry> Items, string Heading, string HeadingIdentifier, int HeadingLevel, bool HasFourColumns);
