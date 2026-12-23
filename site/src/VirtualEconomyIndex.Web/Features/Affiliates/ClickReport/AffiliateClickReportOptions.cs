using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Affiliates.ClickReport;

/// <summary>The section <c>Affiliates:ClickReport</c>.</summary>
public sealed class AffiliateClickReportOptions
{
    public const string SectionName = "Affiliates:ClickReport";

    /// <summary>A marketplace with more clicks than this in a month gets the paid offer (plan section 10.2 step 12).</summary>
    [Range(1, int.MaxValue)]
    public int OfferThreshold { get; set; } = 500;
}
