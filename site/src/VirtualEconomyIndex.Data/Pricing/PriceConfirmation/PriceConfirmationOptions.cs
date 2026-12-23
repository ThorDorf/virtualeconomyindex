using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Pricing.PriceConfirmation;

/// <summary>The limits of <see cref="PriceConfirmationRule"/>, which holds for the games with trading cards.</summary>
public sealed class PriceConfirmationOptions
{
    public const string SectionName = "PriceConfirmation";

    [Range(0, 1000)]
    public decimal AlwaysShownPercent { get; set; } = 20m;

    [Range(1, 1000)]
    public decimal MaximumDayStepPercent { get; set; } = 40m;

    [Range(1, 30)]
    public int MinimumMovedDays { get; set; } = 5;

    [Range(0, 100)]
    public decimal MinimumMovePercent { get; set; } = 1m;

    public PriceConfirmationRule ToRule() => new(AlwaysShownPercent, MaximumDayStepPercent, MinimumMovedDays, MinimumMovePercent);
}
