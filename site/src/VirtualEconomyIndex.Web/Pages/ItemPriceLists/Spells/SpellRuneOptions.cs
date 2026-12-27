using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>A rune of a spell.</summary>
public sealed class SpellRuneOptions
{
    /// <summary>The name in the catalogue.</summary>
    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>How many of it one cast uses.</summary>
    [Range(1, 100)]
    public int Count { get; set; }
}
