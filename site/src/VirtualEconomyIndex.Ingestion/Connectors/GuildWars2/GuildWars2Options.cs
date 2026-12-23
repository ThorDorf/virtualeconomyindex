using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.GuildWars2;

/// <summary>The keys of <c>Connectors:GuildWars2</c> that only this connector reads. Every path is relative to the base address of its host.</summary>
public sealed class GuildWars2Options
{
    public const string SectionName = "Connectors:GuildWars2";

    /// <summary>The best offers of some items; <c>{0}</c> is the list of item identifiers.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string PricesPath { get; set; } = string.Empty;

    /// <summary>The facts of some items; <c>{0}</c> is the list of item identifiers.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string ItemsPath { get; set; } = string.Empty;

    /// <summary>The API answers at most this many identifiers per request.</summary>
    [Range(1, 200)]
    public int ItemsPerRequest { get; set; }

    /// <summary>At DataWars2: what was sold of every item in the last day and the last seven days.</summary>
    [Required]
    public string SalesPath { get; set; } = string.Empty;

    /// <summary>How long a poll waits for the sales before it goes on without them.</summary>
    [Range(1, 40)]
    public int SalesTimeoutSeconds { get; set; }

    /// <summary>At DataWars2: the daily series of some items; <c>{0}</c> is the list of item identifiers, <c>{1}</c> the day before the first one.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*\{1\}.*")]
    public string DailySeriesPath { get; set; } = string.Empty;

    /// <summary>The code of the game currency (<c>currencies.code</c>) the prices are in.</summary>
    [Required]
    [RegularExpression("[A-Z]{3,10}")]
    public string CurrencyCode { get; set; } = string.Empty;
}
