using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.Comparison;

/// <summary>The settings of "Compare with" on the item page, bound from <c>ItemComparison</c> (task WEB-075).</summary>
public sealed class ItemComparisonOptions
{
    public const string SectionName = "ItemComparison";

    /// <summary>The most pictures to choose from.</summary>
    [Range(1, 20)]
    public int MaximumChoices { get; set; } = 8;
}
