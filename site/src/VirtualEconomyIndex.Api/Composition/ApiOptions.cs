using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Api.Composition;

/// <summary>The <c>Api</c> configuration section, with its values in <c>Configuration/Api.PublicData.json</c>.</summary>
public sealed class ApiOptions
{
    public const string SectionName = "Api";

    /// <summary>The switch of the whole interface, its documentation included.</summary>
    public const string EnabledKey = "Features:PublicApi";

    /// <summary>The games whose prices may be passed on. A game joins when its price is our own figure (decision DATA-5).</summary>
    [MinLength(1)]
    public IList<string> GameSlugs { get; } = [];

    /// <summary>A price drawn from fewer marketplaces is left out: it would be the price list of one of them.</summary>
    [Range(2, 100)]
    public int MinimumMarketplaces { get; set; }

    /// <summary>How far back the daily closes of an item go. Index values are never shortened (decision PROD-6).</summary>
    [Range(1, 3650)]
    public int ItemHistoryDays { get; set; }

    [Range(1, 500)]
    public int DefaultPageSize { get; set; }

    [Range(1, 500)]
    public int MaximumPageSize { get; set; }

    /// <summary>The requests one address may make in <see cref="WindowSeconds"/>.</summary>
    [Range(1, int.MaxValue)]
    public int RequestsPerWindow { get; set; }

    [Range(60, int.MaxValue)]
    public int WindowSeconds { get; set; }

    [Range(0, int.MaxValue)]
    public int BrowserCacheSeconds { get; set; }

    [Required]
    public string AttributionText { get; set; } = string.Empty;
}
