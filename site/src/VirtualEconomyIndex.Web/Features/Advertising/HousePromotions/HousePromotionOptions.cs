using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Advertising.HousePromotions;

/// <summary>The <c>Advertising:HousePromotions</c> configuration section: what a slot shows of our own, by name.</summary>
public sealed class HousePromotionOptions
{
    public const string SectionName = "Advertising:HousePromotions";

    public Dictionary<string, HousePromotionDefinition> Promotions { get; } = new(StringComparer.Ordinal);
}

/// <summary>One promotion. Its texts are the resources <c>{name}.Heading</c>, <c>{name}.Text</c> and <c>{name}.Action</c>.</summary>
public sealed class HousePromotionDefinition
{
    /// <summary>A path on this site.</summary>
    [Required]
    public string ActionUrl { get; set; } = string.Empty;

    /// <summary>The switch under <c>Features</c> that must be on, or empty.</summary>
    public string RequiredFeature { get; set; } = string.Empty;
}
