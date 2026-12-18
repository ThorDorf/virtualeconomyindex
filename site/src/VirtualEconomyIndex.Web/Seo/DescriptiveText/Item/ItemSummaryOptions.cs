using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

/// <summary>The thresholds of the item sentence families, bound from <c>DescriptiveText:Item</c>.</summary>
public sealed class ItemSummaryOptions
{
    public const string SectionName = "DescriptiveText:Item";

    /// <summary>A 30-day change beyond plus or minus this many percent is a trend; within it the price is flat.</summary>
    [Range(0.0, 100.0)]
    public decimal FlatTrendPercent { get; set; }

    /// <summary>The fewest priced items a collection needs for the position sentence.</summary>
    [Range(1, 1000)]
    public int MinimumCollectionItems { get; set; }

    /// <summary>The fewest days of stored history the range sentence needs.</summary>
    [Range(1, 3650)]
    public int MinimumHistoryDays { get; set; }
}
