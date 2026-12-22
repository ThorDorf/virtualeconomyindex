using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileHistoryImportJob;

/// <summary>The settings of <see cref="PathOfExileHistoryImportJobBase"/> outside its schedule, from the section <c>HistoryImport:&lt;connector name&gt;</c>; named options by connector name.</summary>
public sealed class PathOfExileHistoryImportJobOptions
{
    /// <summary><c>marketplaces.slug</c> of the exchange whose items get their history.</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>The hour of each day, in Coordinated Universal Time, whose trades give the price of the day.</summary>
    [Range(0, 23)]
    public int HourUtc { get; set; }

    /// <summary>Days requested by one run, one request each. <c>Connectors:PathOfExile:RateLimit</c> must allow them.</summary>
    [Range(1, 100)]
    public int DaysPerRun { get; set; }
}
