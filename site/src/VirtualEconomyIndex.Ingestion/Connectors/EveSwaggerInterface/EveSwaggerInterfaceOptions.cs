using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>The section <c>EveSwaggerInterface</c>: what the connectors of all trade hubs and the readers of the item list and the history share.</summary>
public sealed class EveSwaggerInterfaceOptions
{
    public const string SectionName = "EveSwaggerInterface";

    /// <summary>The trade hub each connector reads, by connector name.</summary>
    [Required]
    [MinLength(1)]
    public Dictionary<string, EveTradeHub> TradeHubs { get; } = new(StringComparer.Ordinal);

    /// <summary>The market that is the same in every hub, where PLEX trades. Its orders are counted to one hub.</summary>
    [Required]
    public EveGlobalMarket GlobalMarket { get; set; } = new();

    /// <summary>Names of market groups the source answers without one, by group.</summary>
    public Dictionary<string, string> MarketGroupNames { get; } = new(StringComparer.Ordinal);

    /// <summary>One page of the market orders of a region; <c>{0}</c> is the region, <c>{1}</c> the page.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*\{1\}.*")]
    public string OrdersPath { get; set; } = string.Empty;

    /// <summary>The daily trades of one item in a region; <c>{0}</c> is the region, <c>{1}</c> the item.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*\{1\}.*")]
    public string HistoryPath { get; set; } = string.Empty;

    /// <summary>How long an item list is reused. It takes two thousand requests, and an import of several steps asks for it in each step.</summary>
    [Range(0, 24)]
    public int ItemListLifetimeHours { get; set; }

    /// <summary>The identifiers of all market groups.</summary>
    [Required]
    public string MarketGroupsPath { get; set; } = string.Empty;

    /// <summary>The name, the parent and the items of one market group; <c>{0}</c> is the group.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string MarketGroupPath { get; set; } = string.Empty;

    /// <summary>Takes a list of identifiers and answers their names.</summary>
    [Required]
    public string NamesPath { get; set; } = string.Empty;

    /// <summary>Pages of orders requested at the same time.</summary>
    [Range(1, 20)]
    public int ParallelRequests { get; set; }

    /// <summary>
    /// The source counts failed requests and shuts out who makes too many. A poll stops when it says that no more than this many are left.
    /// </summary>
    [Range(0, 100)]
    public int MinimumErrorsLeft { get; set; }

    /// <summary>The code of the game currency (<c>currencies.code</c>) the prices are in.</summary>
    [Required]
    [RegularExpression("[A-Z]{3,10}")]
    public string CurrencyCode { get; set; } = string.Empty;
}

/// <summary>The market open from every station: its region, the items traded only there, and the connector its orders are counted to.</summary>
public sealed class EveGlobalMarket
{
    [Required]
    public string ConnectorName { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int RegionIdentifier { get; set; }

    [Required]
    [MinLength(1)]
    public int[] ItemIdentifiers { get; set; } = [];
}

/// <summary>A trade hub: the station whose orders count, and the region its orders are listed in.</summary>
public sealed class EveTradeHub
{
    [Range(1, int.MaxValue)]
    public int RegionIdentifier { get; set; }

    [Range(1, long.MaxValue)]
    public long StationIdentifier { get; set; }
}
