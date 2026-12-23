using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

/// <summary>The <c>Inventory</c> configuration section (architecture section 8).</summary>
public sealed class InventoryOptions
{
    public const string SectionName = "Inventory";

    /// <summary>A profile read less than this long ago is not read again.</summary>
    [Range(1, 1440)]
    public int CacheMinutes { get; set; } = 60;

    /// <summary>How long a result can be opened through its link.</summary>
    [Range(1, 168)]
    public int AnonymousResultHours { get; set; } = 24;

    [Range(1, 1000)]
    public int MaximumProfilesPerVisitorPerHour { get; set; } = 5;

    /// <summary>The most kinds of item one result keeps, the largest quantities first.</summary>
    [Range(1, 5000)]
    public int MaximumHoldings { get; set; } = 5000;
}
