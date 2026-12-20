namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

/// <summary>
/// Gives the value of an index whose definition has <c>Weighting</c> <see cref="IndexDefinitionOptions.DirectValueWeighting"/>,
/// which has no constituents (for example the listed market capitalisation of a game). Registered as a scoped service; the
/// calculation uses the provider whose <see cref="SelectionRuleName"/> equals the definition's <c>SelectionRule</c>.
/// </summary>
public interface IIndexDirectValueProvider
{
    /// <summary>The value of <c>Indexes:Definitions:&lt;IndexSlug&gt;:SelectionRule</c> this provider serves.</summary>
    string SelectionRuleName { get; }

    /// <summary>The unrounded value at <paramref name="asOfUtc"/>, or null when there is none (the value is then not published).</summary>
    Task<decimal?> GetValueAsync(short indexIdentifier, DateTime asOfUtc, CancellationToken cancellationToken);
}
