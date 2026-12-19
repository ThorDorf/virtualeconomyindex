using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>Keeps every batch in memory and writes nothing.</summary>
public sealed class RecordingObservationChangeWriter : IObservationChangeWriter
{
    public List<PollBatch> Batches { get; } = [];

    public Task<PollWriteResult> WriteAsync(PollBatch batch, CancellationToken cancellationToken)
    {
        Batches.Add(batch);
        return Task.FromResult(new PollWriteResult(batch.Observations.Count, 0, 0, 0, 0));
    }
}
