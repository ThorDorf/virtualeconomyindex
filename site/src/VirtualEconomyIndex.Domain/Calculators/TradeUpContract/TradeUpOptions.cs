using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

/// <summary>The settings of a trade-up calculation, read from configuration by the caller.</summary>
/// <param name="CovertRarityRank">The rarity rank of Covert; inputs at or above it are rejected.</param>
/// <param name="NormaliseInputFloats">True to normalise each input float within its own range before taking the mean.</param>
/// <param name="ApplySteamFeeToOutcomes">True to replace each outcome price with what a Steam Community Market seller receives for it.</param>
/// <param name="SteamRates">The Steam Community Market fee rates used when <paramref name="ApplySteamFeeToOutcomes"/> is true.</param>
public sealed record TradeUpOptions(
    int CovertRarityRank,
    bool NormaliseInputFloats,
    bool ApplySteamFeeToOutcomes,
    SteamMarketFeeRates SteamRates);
