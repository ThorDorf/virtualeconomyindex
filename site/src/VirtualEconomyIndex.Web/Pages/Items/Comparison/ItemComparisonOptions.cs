using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.Comparison;

/// <summary>The settings of "Compare with" on the item page, bound from <c>ItemComparison</c> (task WEB-075).</summary>
public sealed class ItemComparisonOptions
{
    public const string SectionName = "ItemComparison";

    /// <summary>The most pictures to choose from.</summary>
    [Range(1, 20)]
    public int MaximumChoices { get; set; } = 8;

    /// <summary>The fewest days both lines must share: a line over a day or two shows nothing. Under 7, because an index ends a day before today.</summary>
    [Range(1, 90)]
    public int MinimumDays { get; set; } = 5;
}
