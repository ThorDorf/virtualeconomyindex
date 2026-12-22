#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// Result of <see cref="CaseExpectedValueCalculator"/>. <paramref name="ExpectedValue"/>, both returns and
/// <paramref name="ChanceOfProfit"/> are <see langword="null"/> when <paramref name="PricedContentShare"/> or one of
/// <paramref name="PricedTierShares"/> is below its minimum; both returns are also <see langword="null"/> when <paramref name="Cost"/> is 0.
/// <paramref name="ReturnRatio"/> is the value stored in <c>container_valuation_daily.return_ratio</c>.
/// The shares count outcomes by their chance; <paramref name="PricedTierShares"/> has one entry per tier, in the order of the input.
/// </summary>
public sealed record CaseExpectedValueResult(
    decimal? ExpectedValue,
    decimal Cost,
    decimal? ReturnOnInvestment,
    decimal? ReturnRatio,
    decimal? ChanceOfProfit,
    decimal PricedContentShare,
    IReadOnlyList<decimal> PricedTierShares,
    IReadOnlyList<ContainerItemContribution> Contributions);
