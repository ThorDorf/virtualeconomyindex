using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>A spell and the runes of one cast.</summary>
public sealed class SpellOptions
{
    [Required]
    public string Name { get; set; } = string.Empty;

    [MinLength(1)]
    [ValidateEnumeratedItems]
    public List<SpellRuneOptions> Runes { get; } = [];
}
