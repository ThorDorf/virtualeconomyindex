#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Final Fantasy XIV item.</summary>
/// <param name="ItemIdentifier">The item identifier of the game.</param>
/// <param name="ItemLevel">The item level, or null when unknown.</param>
/// <param name="HasHighQuality">True when the item is also sold in high quality.</param>
public sealed record FinalFantasy14Item(int ItemIdentifier, int? ItemLevel, bool HasHighQuality) : IItemAttributes;
