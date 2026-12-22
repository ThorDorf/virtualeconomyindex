#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Team Fortress 2 item.</summary>
/// <param name="ItemType">Steam's type text, for example <c>Level 10 Shield</c>, or null.</param>
public sealed record TeamFortress2ItemAttributes(string? ItemType) : IItemAttributes;
