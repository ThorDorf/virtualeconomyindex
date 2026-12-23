#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// The part of <c>items.attributes</c> that an item with a colour of its own has in every game, such as a dye. A game writes the
/// two keys into its own record; the pages read them through this one.
/// </summary>
/// <param name="ColourHex">The colour as "#1e1e1e", or null for an item without a colour of its own.</param>
/// <param name="IsMetallicColour">True when the colour is metallic.</param>
public sealed record ItemColourAttributes(string? ColourHex = null, bool IsMetallicColour = false);
