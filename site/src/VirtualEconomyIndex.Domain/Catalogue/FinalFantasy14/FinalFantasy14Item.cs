#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Final Fantasy XIV item.</summary>
/// <param name="ItemIdentifier">The item identifier of the game.</param>
/// <param name="ItemLevel">The item level, or null when unknown.</param>
/// <param name="HasHighQuality">True when the item is also sold in high quality.</param>
/// <param name="ColourHex">The colour a dye gives, as in <see cref="ItemColourAttributes"/>, or null for any other item.</param>
/// <param name="IsMetallicColour">True when that colour is metallic.</param>
public sealed record FinalFantasy14Item(int ItemIdentifier, int? ItemLevel, bool HasHighQuality, string? ColourHex = null, bool IsMetallicColour = false) : IItemAttributes;
