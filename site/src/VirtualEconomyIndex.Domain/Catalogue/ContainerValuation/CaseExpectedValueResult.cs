#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// Result of <see cref="CaseExpectedValueCalculator"/>. <paramref name="ExpectedValue"/>, both returns and
/// <paramref name="ChanceOfProfit"/> are <see langword="null"/> when <paramref name="PricedContentShare"/> is below the
/// minimum; both returns are also <see langword="null"/> when <paramref name="Cost"/> is 0.
/// <paramref name="ReturnRatio"/> is the value stored in <c>container_valuation_daily.return_ratio</c>.
/// </summary>
public sealed record CaseExpectedValueResult(
    decimal? ExpectedValue,
    decimal Cost,
    decimal? ReturnOnInvestment,
    decimal? ReturnRatio,
    decimal? ChanceOfProfit,
    decimal PricedContentShare,
    IReadOnlyList<ContainerItemContribution> Contributions);
