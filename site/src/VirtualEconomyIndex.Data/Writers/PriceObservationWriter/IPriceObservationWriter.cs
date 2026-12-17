#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Writers;

/// <summary>The only code that inserts raw observations into <c>price_observations</c> (decision DATA-1, TECH-3).</summary>
public interface IPriceObservationWriter
{
    /// <summary>
    /// Inserts the rows in multi-row statements of at most <c>Data:BulkInsertRowsPerStatement</c> rows inside one
    /// transaction. A row whose primary key exists already changes nothing, so writing the same rows twice is harmless.
    /// </summary>
    /// <returns>The number of rows inserted; rows that already existed are not counted.</returns>
    /// <exception cref="ArgumentException">A row has an <c>ObservedAtUtc</c> that is not Coordinated Universal Time or has a fraction of a second; nothing is written.</exception>
    Task<int> WriteAsync(IReadOnlyCollection<PriceObservationRow> rows, CancellationToken cancellationToken);
}
