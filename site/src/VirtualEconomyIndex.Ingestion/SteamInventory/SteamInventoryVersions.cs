using System.Collections.Frozen;

namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>
/// Tells the versions of Doppler skins apart. They share one market name, and only the picture of a piece says which one it is.
/// The list is made from the pictures in the catalogue source (ByMykel/CSGO-API, <c>skins_not_grouped.json</c>).
/// </summary>
public static class SteamInventoryVersions
{
    private const string ResourceName = "VirtualEconomyIndex.Ingestion.SteamInventory.item-versions.txt";

    /// <summary>The last characters of a picture's address are enough to tell all pictures apart.</summary>
    private const int KeyLength = 40;

    private static readonly Lazy<FrozenDictionary<string, string>> Versions = new(Read);

    /// <summary>The version, such as "Ruby" or "Phase 2", or null for a piece without versions.</summary>
    public static string? Of(string? icon) =>
        icon is { Length: >= KeyLength } && Versions.Value.TryGetValue(icon[^KeyLength..], out var version) ? version : null;

    private static FrozenDictionary<string, string> Read()
    {
        using var stream = typeof(SteamInventoryVersions).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"{ResourceName} is missing from the assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToFrozenDictionary(line => line[..KeyLength], line => line[(KeyLength + 1)..], StringComparer.Ordinal);
    }
}
