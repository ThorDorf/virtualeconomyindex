using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>The settings of the origin and selling sections of the item page, bound from <c>ItemsProvenance</c> (task WEB-022).</summary>
public sealed class ItemsProvenanceOptions
{
    public const string SectionName = "ItemsProvenance";

    /// <summary>The methodology page behind the drop probabilities.</summary>
    [Required]
    public string ProbabilityMethodologyPath { get; set; } = string.Empty;

    /// <summary>The calculator behind what remains of a sale on the Steam Community Market.</summary>
    [Required]
    public ItemToolLinkOptions SteamTool { get; set; } = new();

    /// <summary>The calculator behind what remains of a sale on any other marketplace.</summary>
    [Required]
    public ItemToolLinkOptions MarketplaceTool { get; set; } = new();
}

/// <summary>One tool and how it is prefilled.</summary>
public sealed class ItemToolLinkOptions
{
    public string Slug { get; set; } = string.Empty;

    /// <summary>The query string with <c>{item}</c> for the item slug and <c>{price}</c> for the price of the shown variant.</summary>
    public string QueryFormat { get; set; } = string.Empty;
}
