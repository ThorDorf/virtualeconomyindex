#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of an item of Rust, Dota 2 or Team Fortress 2.</summary>
/// <param name="Kind">What the item is, in the words of the source, for example <c>Metal Facemask</c>.</param>
public sealed record SteamGameItem(string Kind) : IItemAttributes;
