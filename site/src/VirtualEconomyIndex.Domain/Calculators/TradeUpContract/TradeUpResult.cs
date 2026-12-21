namespace VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

/// <summary>Outcome odds, output float, expected value, profit and chance of profit of a trade-up contract.</summary>
/// <param name="Outcomes">Every possible outcome, sorted by probability descending, then by name.</param>
/// <param name="MeanFloat">The mean input float (normalised when the option is on), unrounded.</param>
/// <param name="CostCents">The sum of the input prices.</param>
/// <param name="ExpectedValueCents">The probability-weighted outcome price, rounded half up to whole cents; null when an outcome is not priced.</param>
/// <param name="ProfitCents">Expected value minus cost; negative for a loss; null when an outcome is not priced.</param>
/// <param name="ReturnOnInvestmentPercent">Profit times 100 divided by cost, unrounded; null when an outcome is not priced.</param>
/// <param name="ChanceOfProfitPercent">The total probability of outcomes whose price exceeds the cost, unrounded; null when an outcome is not priced.</param>
/// <param name="UnpricedOutcomeCount">How many outcomes have no price.</param>
public sealed record TradeUpResult(
    IReadOnlyList<TradeUpOutcome> Outcomes,
    decimal MeanFloat,
    long CostCents,
    long? ExpectedValueCents,
    long? ProfitCents,
    decimal? ReturnOnInvestmentPercent,
    decimal? ChanceOfProfitPercent,
    int UnpricedOutcomeCount);
