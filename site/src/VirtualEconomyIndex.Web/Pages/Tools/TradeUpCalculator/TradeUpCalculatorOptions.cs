using System.ComponentModel.DataAnnotations;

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
}
