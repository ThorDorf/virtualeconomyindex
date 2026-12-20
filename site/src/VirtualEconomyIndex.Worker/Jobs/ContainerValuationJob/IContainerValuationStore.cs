namespace VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

/// <summary>The database reads and writes of <see cref="ContainerValuationJob"/> (rule 4).</summary>
public interface IContainerValuationStore
{
    /// <summary>
    /// The containers, their contents and odds, and the variants of every container, key and content item with their reference
    /// price and newest daily close on or after <paramref name="oldestCloseDate"/>.
    /// </summary>
    Task<ContainerValuationInput> ReadAsync(DateOnly oldestCloseDate, CancellationToken cancellationToken);

    /// <summary>Upserts the rows by <c>(container_identifier, valuation_date)</c>, at most 1,000 rows a statement (TECH-3).</summary>
    Task UpsertAsync(IReadOnlyList<ContainerValuationRow> rows, CancellationToken cancellationToken);
}
