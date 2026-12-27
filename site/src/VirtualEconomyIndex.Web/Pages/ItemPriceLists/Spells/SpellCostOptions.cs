using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>The spells whose cost of an hour stands on a price list, from the section <c>SpellCosts</c>.</summary>
public sealed class SpellCostOptions
{
    public const string SectionName = "SpellCosts";

    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The price list that shows them.</summary>
    [Required]
    public string ListSlug { get; set; } = string.Empty;

    /// <summary>The connector whose source publishes the guide prices.</summary>
    [Required]
    public string ConnectorName { get; set; } = string.Empty;

    /// <summary>The casts of an hour of training, as the wiki of the game counts them; all listed spells are equally fast.</summary>
    [Range(1, 10000)]
    public int CastsPerHour { get; set; }

    /// <summary>The first day of the first month in the graph.</summary>
    [Required]
    public DateOnly FirstMonth { get; set; }

    /// <summary>The prices of the runes are requested again after this many hours.</summary>
    [Range(1, 168)]
    public int RefreshHours { get; set; }

    /// <summary>The first this many spells have a large number and a line; the table has them all.</summary>
    [Range(1, 6)]
    public int ChartSpellCount { get; set; }

    [MinLength(1)]
    [ValidateEnumeratedItems]
    public List<SpellOptions> Spells { get; } = [];

    /// <summary>Every rune the spells use, once.</summary>
    public IEnumerable<string> RuneNames => Spells.SelectMany(spell => spell.Runes).Select(rune => rune.Name).Distinct(StringComparer.Ordinal);
}
