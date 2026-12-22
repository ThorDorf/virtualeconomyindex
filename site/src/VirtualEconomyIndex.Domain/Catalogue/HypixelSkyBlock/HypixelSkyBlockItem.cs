#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Hypixel SkyBlock item.</summary>
/// <param name="GameIdentifier">The product identifier of the Bazaar, for example <c>ENCHANTED_DIAMOND</c>, with a hyphen for a colon.</param>
public sealed record HypixelSkyBlockItem(string GameIdentifier) : IItemAttributes;
