using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>The settings of the wear, origin, index and tool sections of the item page, bound from <c>ItemsProvenance</c> (task WEB-022).</summary>
public sealed class ItemsProvenanceOptions
{
    public const string SectionName = "ItemsProvenance";

    /// <summary>The methodology page behind the drop probabilities.</summary>
    [Required]
    public string ProbabilityMethodologyPath { get; set; } = string.Empty;

    /// <summary>
    /// The tools an item page links to, in this order. Only a tool that is registered in the <c>ToolCatalogue</c> is linked.
    /// </summary>
    public IReadOnlyList<ItemToolLinkOptions> Tools { get; set; } = [];
}

/// <summary>One tool and how it is prefilled.</summary>
public sealed class ItemToolLinkOptions
{
    public string Slug { get; set; } = string.Empty;

    /// <summary>
    /// The query string with <c>{item}</c> for the item slug and <c>{price}</c> for the price of the shown variant. Without a
    /// price a format that needs one is left out, so the tool opens with its own example.
    /// </summary>
    public string QueryFormat { get; set; } = string.Empty;
}
