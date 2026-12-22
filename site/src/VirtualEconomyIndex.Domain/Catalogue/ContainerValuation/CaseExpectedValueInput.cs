#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// Input of <see cref="CaseExpectedValueCalculator"/>. <paramref name="Cost"/> is the cost of one opening;
/// <paramref name="MinimumPricedShare"/> is the share of all openings, and <paramref name="MinimumPricedTierShare"/> the share
/// of the openings of every single tier, whose outcome must have a price before an expected value is given (0.90 and 0.50 in
/// product specification section 4.1). The second keeps a rare tier that carries much of the value from going missing.
/// </summary>
public sealed record CaseExpectedValueInput(
    IReadOnlyList<ContainerTier> Tiers,
    decimal Cost,
    decimal MinimumPricedShare,
    decimal MinimumPricedTierShare);
