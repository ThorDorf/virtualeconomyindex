using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Web.Components.ItemTint;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The price lists of one game.</summary>
public sealed class ItemPriceListGameOptions
{
    /// <summary>The sources in <c>source_price_daily</c> whose volumes count.</summary>
    public IList<string> VolumeSourceNames { get; } = [];

    /// <summary>The page of the source of the prices, which every list links to.</summary>
    [Required]
    [Url]
    public string SourceUrl { get; set; } = string.Empty;

    /// <summary>The days of the long price change and of the chart: a year, or less for a game whose source does not reach that far back.</summary>
    [Range(31, 365)]
    public int ChangeWindowDays { get; set; }

    /// <summary>The colour of the game on its stages: a hue step of the design system.</summary>
    [Range(0, ItemTintColour.HueCount - 1)]
    public int Tint { get; set; }

    /// <summary>The experience a skill needs for its highest level.</summary>
    public int ExperienceForHighestLevel { get; set; }

    /// <summary>The lists by slug. The slug is the last part of the address and the prefix of the texts of the list.</summary>
    public Dictionary<string, ItemPriceListDefinition> Lists { get; } = new(StringComparer.Ordinal);
}
