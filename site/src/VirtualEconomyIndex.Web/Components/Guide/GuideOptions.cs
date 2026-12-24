using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Components.Guide;

/// <summary>The settings of the guide through the site, section <c>Guide</c>.</summary>
public sealed class GuideOptions
{
    public const string SectionName = "Guide";

    /// <summary>The game the guide walks through when it starts outside a game.</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>How many pages may offer the guide to a visitor who neither takes nor refuses it.</summary>
    [Range(1, 100)]
    public int OfferCount { get; set; }
}
