using System.Text.Json;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The words of an item name that can connect it to other items of its game.</summary>
internal static class ItemNameWords
{
    /// <summary>Words after these are not used; the statement has one condition per word.</summary>
    internal const int MaximumCount = 4;

    private const int MinimumLength = 3;

    /// <summary>
    /// The first <see cref="MaximumCount"/> different words of at least three characters with a letter in them. A word holds letters,
    /// digits and apostrophes only, so it is safe inside a <c>LIKE</c> pattern.
    /// </summary>
    internal static IReadOnlyList<string> Read(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var words = new string([.. name.Select(character => char.IsLetterOrDigit(character) || character == '\'' ? character : ' ')]);
        return words
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length >= MinimumLength && word.Any(char.IsLetter))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaximumCount)
            .ToList();
    }

    /// <summary>
    /// The part of an item name that says what the item is. A trading card is named "Dark Magician Girl (Starlight Rare) MFC-000"; its
    /// edition and its number would relate it to every other card of its set, so only "Dark Magician Girl" counts.
    /// </summary>
    internal static string NameOf(string itemName, string? attributesJson)
    {
        try
        {
            return GameAttributeSerializer.Deserialize<CardFacts>(attributesJson)?.CardName is { Length: > 0 } cardName
                ? cardName.Split(" (", 2)[0]
                : itemName;
        }
        catch (JsonException)
        {
            return itemName;
        }
    }

    private sealed record CardFacts(string? CardName);
}
