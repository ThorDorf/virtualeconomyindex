using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>The <c>LiveExchange</c> configuration section (<c>Configuration/Web.LiveExchange.json</c>).</summary>
public sealed class LiveExchangeOptions
{
    public const string SectionName = "LiveExchange";

    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The connector whose source publishes the trades of five minutes.</summary>
    [Required]
    public string ConnectorName { get; set; } = string.Empty;

    /// <summary>The marketplace whose identifiers the source uses.</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    [Required]
    [Url]
    public string SourceUrl { get; set; } = string.Empty;

    /// <summary>The number of items that pass by: those on which the most coins were spent.</summary>
    [Range(10, 1000)]
    public int MaximumSaleCount { get; set; } = 220;

    /// <summary>With fewer items than this the page says that it is quiet.</summary>
    [Range(1, 1000)]
    public int MinimumSaleCount { get; set; } = 20;

    /// <summary>An item with at least this price fills the screen.</summary>
    [Range(1, double.MaxValue)]
    public decimal LargeSalePrice { get; set; } = 140_000_000m;

    /// <summary>The number of items in the list below.</summary>
    [Range(1, 100)]
    public int ListedSaleCount { get; set; } = 10;

    /// <summary>How long after the end of five minutes the source has them.</summary>
    [Range(0, 600)]
    public int PublishDelaySeconds { get; set; } = 45;

    /// <summary>The pause after a request that failed or brought nothing new.</summary>
    [Range(5, 600)]
    public int RetrySeconds { get; set; } = 30;

    /// <summary>How long a visitor waits for the source before the page shows the minutes it has.</summary>
    [Range(1, 60)]
    public int FetchTimeoutSeconds { get; set; } = 8;

    /// <summary>Older trades are not "right now" and are not shown.</summary>
    [Range(10, 1440)]
    public int MaximumAgeMinutes { get; set; } = 60;

    /// <summary>The hue step of the page, 0 to 11.</summary>
    [Range(0, 11)]
    public int Tint { get; set; } = 3;
}
