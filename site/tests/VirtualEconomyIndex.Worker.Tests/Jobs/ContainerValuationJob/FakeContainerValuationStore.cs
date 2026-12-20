using VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ContainerValuationJob;

/// <summary>An in-memory <see cref="IContainerValuationStore"/> that returns a prepared input and records the upserts.</summary>
internal sealed class FakeContainerValuationStore(ContainerValuationInput input) : IContainerValuationStore
{
    public List<DateOnly> OldestCloseDates { get; } = [];

    public List<IReadOnlyList<ContainerValuationRow>> Upserts { get; } = [];

    public Task<ContainerValuationInput> ReadAsync(DateOnly oldestCloseDate, CancellationToken cancellationToken)
    {
        OldestCloseDates.Add(oldestCloseDate);
        return Task.FromResult(input);
    }

    public Task UpsertAsync(IReadOnlyList<ContainerValuationRow> rows, CancellationToken cancellationToken)
    {
        Upserts.Add(rows);
        return Task.CompletedTask;
    }
}
