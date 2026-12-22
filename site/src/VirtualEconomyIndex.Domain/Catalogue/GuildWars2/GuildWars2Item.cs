#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Guild Wars 2 item.</summary>
/// <param name="ItemIdentifier">The item identifier of the game.</param>
/// <param name="Type">The item type of the game, for example <c>CraftingMaterial</c>.</param>
public sealed record GuildWars2Item(int ItemIdentifier, string Type) : IItemAttributes;
