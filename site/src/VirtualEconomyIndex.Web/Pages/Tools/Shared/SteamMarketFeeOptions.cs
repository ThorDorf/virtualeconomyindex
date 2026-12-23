using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The <c>Tools:SteamMarketFee</c> configuration section: the two Steam Community Market fee rates in percent.</summary>
public sealed class SteamMarketFeeOptions
{
    public const string SectionName = "Tools:SteamMarketFee";

    [Range(typeof(decimal), "0", "100")]
    public decimal SteamFeePercent { get; set; } = 5m;

    [Range(typeof(decimal), "0", "100")]
    public decimal PublisherFeePercent { get; set; } = 10m;

    /// <summary>The highest price of one listing in dollars, from the Community Market questions of Steam Support.</summary>
    [Range(typeof(decimal), "1", "1000000")]
    public decimal MaximumBuyerPriceDollars { get; set; } = 1800m;

    public SteamMarketFeeRates ToRates() => new(SteamFeePercent, PublisherFeePercent);
}
