using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>The section <c>AlbionOnlineData</c>: what the connectors of all cities and the reader of the past trades share.</summary>
public sealed class AlbionOnlineDataOptions
{
    public const string SectionName = "AlbionOnlineData";

    /// <summary>The city each connector reads, by connector name, spelled as the source spells it.</summary>
    [Required]
    [MinLength(1)]
    public Dictionary<string, string> Cities { get; } = new(StringComparer.Ordinal);

    /// <summary>The connector whose client, and so whose request limit, every request uses: one request covers all cities.</summary>
    [Required]
    public string RequestConnectorName { get; set; } = string.Empty;

    /// <summary>The current prices of several items; <c>{0}</c> is the item identifiers, <c>{1}</c> the cities.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*\{1\}.*")]
    public string PricesPath { get; set; } = string.Empty;

    /// <summary>The daily trades of several items; <c>{0}</c> is the item identifiers, <c>{1}</c> the cities, <c>{2}</c> the first day, <c>{3}</c> the day after the last.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*\{1\}.*\{2\}.*\{3\}.*")]
    public string TradesPath { get; set; } = string.Empty;

    /// <summary>The longest list of item identifiers in one address. The source accepts addresses of at most 4,096 characters.</summary>
    [Range(100, 3800)]
    public int MaximumIdentifierCharacters { get; set; }

    /// <summary>Price requests at the same time.</summary>
    [Range(1, 8)]
    public int ParallelRequests { get; set; }

    /// <summary>How long the prices of one round are shared between the cities. Shorter than the polling interval, or a poll reads old answers again.</summary>
    [Range(1, 1440)]
    public int SnapshotLifetimeMinutes { get; set; }

    /// <summary>Players upload the prices. One uploaded longer ago than this many hours is not a current price (decision PROD-5).</summary>
    [Range(1, 720)]
    public int MaximumPriceAgeHours { get; set; }

    /// <summary>The code of the game currency (<c>currencies.code</c>) the prices are in.</summary>
    [Required]
    [RegularExpression("[A-Z]{3,10}")]
    public string CurrencyCode { get; set; } = string.Empty;
}
