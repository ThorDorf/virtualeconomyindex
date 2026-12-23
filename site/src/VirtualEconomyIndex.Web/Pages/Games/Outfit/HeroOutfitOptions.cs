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

    /// <summary>A set whose parts cost more than this many times the same set sold as one item is left out: one of the offers is a joke.</summary>
    [Range(typeof(decimal), "1", "100")]
    public decimal MaximumTotalToWholeSet { get; set; } = 3;
}
