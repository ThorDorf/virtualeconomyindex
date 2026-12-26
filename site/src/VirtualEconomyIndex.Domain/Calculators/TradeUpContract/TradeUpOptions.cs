using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

/// <summary>The settings of a trade-up calculation, read from configuration by the caller.</summary>
/// <param name="RequiredInputCount">How many inputs the contract takes: <see cref="TradeUpValidator.InputCount"/>, or <see cref="TradeUpValidator.CovertInputCount"/> for Covert inputs.</param>
/// <param name="NormaliseInputFloats">True to normalise each input float within its own range before taking the mean.</param>
/// <param name="ApplySteamFeeToOutcomes">True to replace each outcome price with what a Steam Community Market seller receives for it.</param>
/// <param name="SteamRates">The Steam Community Market fee rates used when <paramref name="ApplySteamFeeToOutcomes"/> is true.</param>
public sealed record TradeUpOptions(
    int RequiredInputCount,
    bool NormaliseInputFloats,
    bool ApplySteamFeeToOutcomes,
    SteamMarketFeeRates SteamRates)
{
    /// <summary>What another marketplace keeps of a sale, in percent; used when <see cref="ApplySteamFeeToOutcomes"/> is false.</summary>
    public decimal SellerFeePercent { get; init; }

    /// <summary>The highest price of one listing on the Steam Community Market; an outcome worth more is sold there for this. Null for no limit.</summary>
    public long? SteamMaximumBuyerPriceCents { get; init; }
}
