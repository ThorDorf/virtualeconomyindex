namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

/// <summary>
/// Chooses the constituents of an index at a rebalance (product specification section 4.2). An index definition implements it
/// and registers it as a scoped service; the daily close job calls the rule whose <see cref="SelectionRuleName"/> equals the
/// definition's <c>SelectionRule</c>.
/// </summary>
public interface IIndexSelectionRule
{
    /// <summary>The value of <c>Indexes:Definitions:&lt;IndexSlug&gt;:SelectionRule</c> this rule serves.</summary>
    string SelectionRuleName { get; }

    /// <summary>The candidates with their weighting values, at most <see cref="IndexDefinitionOptions.ConstituentCount"/> when that is above 0.</summary>
    Task<IReadOnlyList<IndexCandidate>> SelectAsync(
        IndexDefinitionOptions definition,
        short indexIdentifier,
        DateOnly asOfDate,
        CancellationToken cancellationToken);
}
