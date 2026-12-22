#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Guild Wars 2 item.</summary>
/// <param name="ItemIdentifier">The item identifier of the game.</param>
/// <param name="Type">The item type of the game, for example <c>CraftingMaterial</c>.</param>
/// <param name="Rarity">The rarity of the game, for example <c>Exotic</c>.</param>
/// <param name="Level">The character level the item needs; 0 for none.</param>
/// <param name="VendorValue">What a merchant in the game pays, in copper.</param>
public sealed record GuildWars2Item(int ItemIdentifier, string Type, string Rarity, int Level, int VendorValue) : IItemAttributes;
