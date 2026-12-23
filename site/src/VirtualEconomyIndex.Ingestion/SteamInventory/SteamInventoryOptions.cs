using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>The <c>SteamInventory</c> configuration section. The address and the request rate are in <c>Connectors:SteamInventory</c>.</summary>
public sealed class SteamInventoryOptions
{
    public const string SectionName = "SteamInventory";

    /// <summary>Items asked for in one request.</summary>
    [Range(1, 5000)]
    public int PageSize { get; set; } = 2000;

    [Range(1, 20)]
    public int MaximumPages { get; set; } = 5;

    /// <summary>The time one read may take with all its pages and waiting; the line of visitors waits for it.</summary>
    [Range(1, 120)]
    public int MaximumReadSeconds { get; set; } = 90;

    /// <summary>The Steam application and inventory context of each game, by game slug.</summary>
    public IDictionary<string, SteamInventoryGameOptions> Games { get; init; } = new Dictionary<string, SteamInventoryGameOptions>(StringComparer.Ordinal);
}
