using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Web.Components.ItemTint;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The price lists of one game.</summary>
public sealed class ItemPriceListGameOptions
{
    /// <summary>The level the training lists count to. The experience of each level below it is a fixed formula of the games (level-bar.js).</summary>
    public const int HighestLevel = 99;

    /// <summary>The sources in <c>source_price_daily</c> whose volumes count.</summary>
    public IList<string> VolumeSourceNames { get; } = [];

    /// <summary>The page of the source of the prices, which every list links to.</summary>
    [Required]
    [Url]
    public string SourceUrl { get; set; } = string.Empty;

    /// <summary>The days of the long price change and of the chart: a year, or less for a game whose source does not reach that far back.</summary>
    [Range(31, 365)]
    public int ChangeWindowDays { get; set; }

    /// <summary>The units of the stored prices in one unit of the value traded: prices of Guild Wars 2 are in copper, its trade is counted in gold.</summary>
    [Range(1, 1000000)]
    public int UnitsPerTradedValue { get; set; } = 1;

    /// <summary>The days of the long price change of a list.</summary>
    public int ChangeWindowDaysOf(string listSlug) => Lists[listSlug].ChangeWindowDays ?? ChangeWindowDays;

    /// <summary>The colour of the game on its stages: a hue step of the design system.</summary>
    [Range(0, ItemTintColour.HueCount - 1)]
    public int Tint { get; set; }

    /// <summary>The experience a skill needs for its highest level.</summary>
    public int ExperienceForHighestLevel { get; set; }

    /// <summary>The tax of the exchange on a sale, in percent.</summary>
    [Range(0, 100)]
    public decimal SaleTaxPercent { get; set; }

    /// <summary>The price from which a sale is taxed.</summary>
    public decimal SaleTaxStartPrice { get; set; }

    /// <summary>The most tax on one item; null where the exchange names no maximum.</summary>
    public decimal? MaximumSaleTax { get; set; }

    /// <summary>What a seller keeps of <paramref name="price"/>; the tax is rounded down to whole coins.</summary>
    public decimal AfterSaleTax(decimal price) =>
        price < SaleTaxStartPrice ? price : price - Math.Min(MaximumSaleTax ?? decimal.MaxValue, Math.Floor(price * SaleTaxPercent / 100m));

    /// <summary>The items that open the page of the game and one of its lists, one at a time; null for a game without them.</summary>
    public ItemPriceListShowroom? Showroom { get; set; }

    /// <summary>The lists by slug. The slug is the last part of the address and the prefix of the texts of the list.</summary>
    public Dictionary<string, ItemPriceListDefinition> Lists { get; } = new(StringComparer.Ordinal);
}
