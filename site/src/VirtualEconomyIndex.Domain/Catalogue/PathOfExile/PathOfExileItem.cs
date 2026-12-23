#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Path of Exile item.</summary>
/// <param name="GameIdentifier">The identifier the game gives the item, for example <c>Currency/CurrencyModValues</c>.</param>
public sealed record PathOfExileItem(string GameIdentifier) : IItemAttributes;
