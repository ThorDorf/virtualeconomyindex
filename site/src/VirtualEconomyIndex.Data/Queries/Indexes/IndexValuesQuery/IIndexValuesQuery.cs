using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>Reads the ordered values of one index for charts, the API and embeds (data model section 7, row <c>IndexValues</c>).</summary>
public interface IIndexValuesQuery
{
    /// <summary>
    /// Returns the values of <paramref name="indexIdentifier"/> with a period start from <paramref name="fromUtc"/> to
    /// <paramref name="toUtc"/> (both inclusive), ascending by time. Provisional daily rows are returned with <c>IsFinal</c> false.
    /// Returns <c>null</c> when the index does not exist, and an empty result when the range holds no values.
    /// </summary>
    Task<IndexValuesReadModel?> GetAsync(
        short indexIdentifier,
        DateTime fromUtc,
        DateTime toUtc,
        IndexValueGranularity granularity,
        CancellationToken cancellationToken);
}
