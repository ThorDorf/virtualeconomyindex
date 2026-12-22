#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Warframe item.</summary>
/// <param name="MaximumRank">The highest rank of a mod or an arcane; null for an item without ranks.</param>
public sealed record WarframeItem(int? MaximumRank) : IItemAttributes;
