#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Pokémon card: one card of one set, in every finish it was printed in.</summary>
/// <param name="CardName">The name printed on the card without number and set, such as <c>Umbreon VMAX (Alternate Art Secret)</c>.</param>
/// <param name="ProductIdentifier">The product identifier at TCGplayer.</param>
/// <param name="SetIdentifier">The identifier of the set at TCGplayer.</param>
/// <param name="SetName">The set name as the site shows it.</param>
/// <param name="Number">The number printed on the card, such as <c>215/203</c>.</param>
/// <param name="Rarity">The rarity as the source names it, or null.</param>
/// <param name="CardType">The kind of card or its energy type as the source names it, or null.</param>
public sealed record PokemonCard(
    string CardName,
    int ProductIdentifier,
    int SetIdentifier,
    string SetName,
    string Number,
    string? Rarity,
    string? CardType) : IItemAttributes;
