using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Games.Outfit;

/// <summary>The <c>HeroOutfits</c> configuration section: the complete sets shown on the hub of a game with heroes.</summary>
public sealed class HeroOutfitOptions
{
    public const string SectionName = "HeroOutfits";

    /// <summary>The heroes to choose from, each with the most expensive set known for them.</summary>
    [Range(1, 20)]
    public int MaximumOutfits { get; set; } = 6;

    /// <summary>A set with fewer parts does not dress a hero.</summary>
    [Range(2, 10)]
    public int MinimumParts { get; set; } = 3;
}
