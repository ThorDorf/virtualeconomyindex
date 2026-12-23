#pragma warning disable IDE0130
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of an item of Rust, Dota 2 or Team Fortress 2. The hero and the set are known only for Dota 2 items whose market page was read.</summary>
/// <param name="Kind">What the item is, in the words of the source, for example <c>Metal Facemask</c>.</param>
/// <param name="Hero">The hero who wears it, for example <c>Sand King</c>.</param>
/// <param name="SetName">The set it belongs to.</param>
/// <param name="SetParts">The names of every part of that set, this item included.</param>
public sealed record SteamGameItem(
    string Kind,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Hero = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SetName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? SetParts = null) : IItemAttributes;
