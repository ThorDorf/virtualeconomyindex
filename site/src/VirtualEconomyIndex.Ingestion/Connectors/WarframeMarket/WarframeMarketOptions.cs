using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.WarframeMarket;

/// <summary>The keys of <c>Connectors:WarframeMarket</c> that only this connector reads. Every path is relative to the base address of its host.</summary>
public sealed class WarframeMarketOptions
{
    public const string SectionName = "Connectors:WarframeMarket";

    /// <summary>Every item that can be traded.</summary>
    [Required]
    public string ItemsPath { get; set; } = string.Empty;

    /// <summary>The parts of a set; <c>{0}</c> is the item.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string SetPath { get; set; } = string.Empty;

    /// <summary>The best orders of players who are online; <c>{0}</c> is the item.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string OrdersPath { get; set; } = string.Empty;

    /// <summary>Follows <see cref="OrdersPath"/> for a mod or an arcane; <c>{0}</c> is the rank.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string RankQuery { get; set; } = string.Empty;

    /// <summary>One request per item, so a poll asks for only this many and the next one goes on from there.</summary>
    [Range(1, 200)]
    public int ItemsPerPoll { get; set; }

    /// <summary>At relics.run: the trades of every item on one day; <c>{0}</c> is the day.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string DailyTradesPath { get; set; } = string.Empty;

    /// <summary>The code of the game currency (<c>currencies.code</c>) the prices are in.</summary>
    [Required]
    [RegularExpression("[A-Z]{3,10}")]
    public string CurrencyCode { get; set; } = string.Empty;
}
