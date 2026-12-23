using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Web.Tests.Features.Analytics;

internal sealed class RecordingVisitCounterWriter : IVisitCounterWriter
{
    private readonly object gate = new();
    private readonly List<(DateOnly Day, string SourceKey, long Count)> calls = [];

    public bool Throws { get; set; }

    /// <summary>Throws once this many calls were recorded; null never throws.</summary>
    public int? ThrowsAfter { get; set; }

    public IReadOnlyList<(DateOnly Day, string SourceKey, long Count)> Calls
    {
        get
        {
            lock (gate)
            {
                return [.. calls];
            }
        }
    }

    public Task IncrementAsync(DateOnly visitDate, string sourceKey, CancellationToken cancellationToken) =>
        AddAsync(visitDate, sourceKey, 1, cancellationToken);

    public Task AddAsync(DateOnly visitDate, string sourceKey, long count, CancellationToken cancellationToken)
    {
        if (Throws || Calls.Count >= ThrowsAfter)
        {
            throw new InvalidOperationException("The database is down.");
        }

        lock (gate)
        {
            calls.Add((visitDate, sourceKey, count));
        }

        return Task.CompletedTask;
    }
}
