#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// Input of <see cref="CaseExpectedValueCalculator"/>. <paramref name="Cost"/> is the cost of one opening;
/// <paramref name="MinimumPricedShare"/> is the share of outcomes that must be priced before an expected value is given
/// (0.90 in product specification section 4.1).
/// </summary>
public sealed record CaseExpectedValueInput(IReadOnlyList<ContainerTier> Tiers, decimal Cost, decimal MinimumPricedShare);
