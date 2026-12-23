using System.Buffers;
using System.Text.Json;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The rarity printed on a trading card. It stands in <c>items.attributes</c>, because every source names its own.</summary>
internal static class TradingCardRarity
{
    private const string PropertyName = "rarity";

    /// <summary>What would mean something else in a LIKE pattern or in JSON; no source uses them in a rarity.</summary>
    private static readonly SearchValues<char> Unsafe = SearchValues.Create("%_\\\"");

    /// <summary>The rarity in the attributes, or null.</summary>
    public static string? Read(string? attributesJson)
    {
        if (string.IsNullOrEmpty(attributesJson))
        {
            return null;
        }

        using var document = JsonDocument.Parse(attributesJson);
        return document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty(PropertyName, out var rarity)
            && rarity.ValueKind == JsonValueKind.String
            && rarity.GetString() is { Length: > 0 } name
            && !name.AsSpan().ContainsAny(Unsafe)
                ? name
                : null;
    }

    /// <summary>The LIKE pattern of the attributes with this rarity as MySQL prints them, or null when the text cannot be one.</summary>
    public static string? PatternOf(string rarity) =>
        rarity.AsSpan().ContainsAny(Unsafe) ? null : $"%\"{PropertyName}\": \"{rarity}\"%";
}
