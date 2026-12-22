using System.Security.Cryptography;
using System.Text;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamGameCatalogue;

/// <summary>One item of a Steam game. Every market hash name is one item with one <c>standard</c> variant.</summary>
/// <param name="SourceKey">The stable key for <c>items.source_key</c>.</param>
/// <param name="MarketHashName">The market hash name exactly as received.</param>
/// <param name="Name">The display name.</param>
/// <param name="ItemType">Steam's type text, for example <c>Level 10 Shield</c>, or null.</param>
/// <param name="NameColourHex">The colour Steam gives the name (rarity or quality), with a leading <c>#</c>, or null.</param>
/// <param name="ImageSourceUrl">The image address, or null.</param>
public sealed record SteamGameCatalogueItem(
    string SourceKey,
    string MarketHashName,
    string Name,
    string? ItemType,
    string? NameColourHex,
    string? ImageSourceUrl)
{
    /// <summary>The length of the column <c>items.source_key</c>.</summary>
    private const int MaximumSourceKeyLength = 100;

    /// <summary>The market hash name itself, or its SHA-256 when the name does not fit the column.</summary>
    public static string CreateSourceKey(string marketHashName)
    {
        ArgumentNullException.ThrowIfNull(marketHashName);

        return marketHashName.Length <= MaximumSourceKeyLength
            ? marketHashName
            : Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(marketHashName)));
    }
}

/// <summary>One page of a pass over a game's market.</summary>
/// <param name="Items">The items of the page.</param>
/// <param name="SkippedRowCount">The malformed rows.</param>
/// <param name="TotalCount">The number of rows Steam reports for the whole game.</param>
/// <param name="NextOffset">Where the next page starts, or null when the pass is finished.</param>
public sealed record SteamGameCataloguePage(
    IReadOnlyList<SteamGameCatalogueItem> Items,
    int SkippedRowCount,
    int TotalCount,
    int? NextOffset);
