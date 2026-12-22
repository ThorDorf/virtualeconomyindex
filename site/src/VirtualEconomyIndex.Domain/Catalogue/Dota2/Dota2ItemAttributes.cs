#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Dota 2 item.</summary>
/// <param name="ItemType">Steam's type text, for example <c>Rare Wearable</c>, or null.</param>
public sealed record Dota2ItemAttributes(string? ItemType) : IItemAttributes;
