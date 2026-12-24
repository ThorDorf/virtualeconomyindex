#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of an Albion Online item.</summary>
/// <param name="ItemIdentifier">The identifier of the game without the enchantment, for example "T4_BAG".</param>
/// <param name="Tier">1 to 8, or null for an item without a tier.</param>
public sealed record AlbionOnlineItemAttributes(string ItemIdentifier, int? Tier) : IItemAttributes;
