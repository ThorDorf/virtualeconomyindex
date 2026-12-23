using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>The <c>Tools:TradeUpCalculator</c> configuration section.</summary>
public sealed class TradeUpCalculatorOptions
{
    public const string SectionName = "Tools:TradeUpCalculator";

    /// <summary>True to scale each input float within its own range before the mean is taken.</summary>
    public bool NormaliseInputFloats { get; set; }

    /// <summary>The name of the rarity from which inputs are refused. Its rank differs between catalogues, its name does not.</summary>
    [Required]
    public string CovertRarityName { get; set; } = string.Empty;

    /// <summary>The rarities a visitor can take skins from, lowest first, by their names in the catalogue.</summary>
    [MinLength(1)]
    public IList<string> Rarities { get; } = [];

    /// <summary>How many of the best, second best and further skins the page opens with; together ten.</summary>
    [MinLength(1)]
    public IList<int> ExampleCounts { get; } = [];

    /// <summary>How many skins the strip offers.</summary>
    [Range(1, 200)]
    public int OfferedSkins { get; set; } = 30;

    /// <summary>Ten of a skin that would return more than this is a wrong price far more often than a chance, so the strip leaves it out.</summary>
    [Range(typeof(decimal), "0", "1000")]
    public decimal MaximumOfferedReturnPercent { get; set; } = 40m;

    /// <summary>A contract the page recommends by itself uses only prices from at least this many marketplaces.</summary>
    [Range(1, 20)]
    public int MinimumMarketplaces { get; set; } = 2;

    /// <summary>And only prices whose highest marketplace is at most this much above the lowest.</summary>
    [Range(typeof(decimal), "0", "1000")]
    public decimal MaximumPriceSpreadPercent { get; set; } = 30m;

    /// <summary>And only prices calculated in the last hours.</summary>
    [Range(1, 720)]
    public int MaximumPriceAgeHours { get; set; } = 24;

    /// <summary>The contracts the page opens with when no skin pays off, ten of one skin each; the first one with a price for everything is shown.</summary>
    [MaxLength(ITradeUpContractQuery.MaximumReferences)]
    public IList<TradeUpExampleOptions> Examples { get; } = [];
}
