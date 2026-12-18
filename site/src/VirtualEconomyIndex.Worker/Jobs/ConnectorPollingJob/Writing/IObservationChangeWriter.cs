namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

/// <summary>
/// Turns the matched observations of one poll into dollar prices, rejects outliers, writes only what changed and marks
/// delistings (architecture section 5.2, steps 2 and 4 to 7; data model section 3, "Write rule"). Writing the same batch
/// twice adds no observation.
/// </summary>
public interface IObservationChangeWriter
{
    Task<PollWriteResult> WriteAsync(PollBatch batch, CancellationToken cancellationToken);
}
