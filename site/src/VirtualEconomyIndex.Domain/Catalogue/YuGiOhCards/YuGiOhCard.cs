#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Yu-Gi-Oh! card: one card of one set in one rarity, in every edition it was printed in.</summary>
/// <param name="CardName">The name of the card, with the rarity or picture the source adds, such as <c>Dark Magician (Ghost Rare)</c>.</param>
/// <param name="ProductIdentifier">The product identifier at TCGplayer.</param>
/// <param name="SetIdentifier">The identifier of the set at TCGplayer.</param>
/// <param name="SetName">The set name as the site shows it.</param>
/// <param name="Number">The set code printed on the card, such as <c>LOB-001</c>.</param>
/// <param name="Rarity">The rarity as the source names it, or null.</param>
/// <param name="CardType">The kind of card as the source names it, such as <c>Normal Monster</c>, or null.</param>
public sealed record YuGiOhCard(
    string CardName,
    int ProductIdentifier,
    int SetIdentifier,
    string SetName,
    string Number,
    string? Rarity,
    string? CardType) : IItemAttributes;
