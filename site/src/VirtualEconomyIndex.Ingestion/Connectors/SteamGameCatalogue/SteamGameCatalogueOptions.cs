using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamGameCatalogue;

/// <summary>Bound from <c>Connectors:SteamGameCatalogue</c>. A game is read only when both its own switch and <see cref="Enabled"/> are on.</summary>
public sealed class SteamGameCatalogueOptions
{
    public const string SectionName = "Connectors:SteamGameCatalogue";

    public bool Enabled { get; set; }

    /// <summary>Rows asked for per page. Steam may answer with fewer; the next offset follows the rows received.</summary>
    [Range(1, 100)]
    public int PageSize { get; set; }

    /// <summary>The address in front of <c>icon_url</c>.</summary>
    [Required]
    [Url]
    public string ImageBaseAddress { get; set; } = string.Empty;

    /// <summary>The games, keyed by game slug (for example <c>rust</c>).</summary>
    public Dictionary<string, SteamGameCatalogueGameOptions> Games { get; set; } = new(StringComparer.Ordinal);
}

/// <summary>One Steam application.</summary>
public sealed class SteamGameCatalogueGameOptions
{
    public bool Enabled { get; set; }

    /// <summary>The Steam application identifier.</summary>
    public string SourceGameKey { get; set; } = string.Empty;
}
