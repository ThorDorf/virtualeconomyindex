using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>The section <c>Roblox</c>: where the prices of Roblox are kept and how they are read.</summary>
public sealed class RobloxOptions
{
    public const string SectionName = "Roblox";

    /// <summary>The file with the prices read since the site was published, from the content root.</summary>
    [Required]
    public string PriceFile { get; set; } = string.Empty;

    /// <summary>How old a price may be before it is read again.</summary>
    [Range(1, 10080)]
    public int RefreshMinutes { get; set; }

    [Range(100, 10000)]
    public int MillisecondsBetweenRequests { get; set; }

    /// <summary>The number of each game in the addresses of Roblox, by its name in ours. A game left out is not read any more.</summary>
    [MinLength(1)]
    public Dictionary<string, long> Games { get; set; } = [];

    /// <summary>An offer above this many times the last known sales is a joke and no price.</summary>
    [Range(2, 1000)]
    public int MaximumMultipleOfLastSales { get; set; }

    /// <summary>What one Robux costs in the package of 1,000 for $9.99 on roblox.com.</summary>
    [Range(0.0001, 1)]
    public decimal DollarsPerRobux { get; set; }

    /// <summary>The address names of the limited items at the top of the overview.</summary>
    [MinLength(1)]
    public List<string> WellKnownItems { get; set; } = [];
}
