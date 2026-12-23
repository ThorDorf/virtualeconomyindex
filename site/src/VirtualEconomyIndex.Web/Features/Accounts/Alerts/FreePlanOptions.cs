using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

/// <summary>What a free account may have, section <c>Plans:Free</c> (decision MON-1).</summary>
public sealed class FreePlanOptions
{
    public const string SectionName = "Plans:Free";

    [Range(1, 100000)]
    public int MaximumAlerts { get; set; }
}
