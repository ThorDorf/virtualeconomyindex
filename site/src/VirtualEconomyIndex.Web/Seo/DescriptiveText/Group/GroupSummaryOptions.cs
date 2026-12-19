using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

/// <summary>The thresholds of the group sentence families, bound from <c>DescriptiveText:Group</c>.</summary>
public sealed class GroupSummaryOptions
{
    public const string SectionName = "DescriptiveText:Group";

    /// <summary>A 30-day median change beyond plus or minus this many percent is a trend; within it the median is flat.</summary>
    [Range(0.0, 100.0)]
    public decimal FlatTrendPercent { get; set; }
}
