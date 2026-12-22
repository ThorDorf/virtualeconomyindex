#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Rust item.</summary>
/// <param name="ItemType">Steam's type text, or null.</param>
public sealed record RustItemAttributes(string? ItemType) : IItemAttributes;
