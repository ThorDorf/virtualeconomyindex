#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// Adds visits to the first-party visit counter of <c>visit_counters</c> (data model section 2.8): one number per day
/// and source key. Stores only the date, the source key and the count; no cookie, address or identifier.
/// </summary>
public interface IVisitCounterWriter
{
    /// <summary>Adds one visit to the counter of <paramref name="visitDate"/> and <paramref name="sourceKey"/>. Runs exactly one SQL statement.</summary>
    /// <exception cref="ArgumentException">The source key is empty or longer than 32 characters.</exception>
    Task IncrementAsync(DateOnly visitDate, string sourceKey, CancellationToken cancellationToken);

    /// <summary>
    /// Adds <paramref name="count"/> visits to the counter of <paramref name="visitDate"/> and <paramref name="sourceKey"/>.
    /// Used to flush in-memory page-view counts. A count below 1 writes nothing.
    /// </summary>
    /// <exception cref="ArgumentException">The source key is empty or longer than 32 characters.</exception>
    Task AddAsync(DateOnly visitDate, string sourceKey, long count, CancellationToken cancellationToken);
}
