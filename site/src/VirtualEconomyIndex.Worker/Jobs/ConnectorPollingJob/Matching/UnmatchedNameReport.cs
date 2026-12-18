using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;

/// <summary>Counts the distinct market hash names that matched no variant and keeps the first few in arrival order for the log.</summary>
public sealed class UnmatchedNameReport
{
    private static readonly Action<ILogger, string, int, int, string, Exception?> LogUnmatchedNames = LoggerMessage.Define<string, int, int, string>(
        LogLevel.Warning,
        new EventId(1, "UnmatchedMarketHashNames"),
        "Connector {ConnectorName} returned {UnmatchedNameCount} market hash names that match no variant; first {SampleSize}: {UnmatchedNames}");

    private readonly int sampleSize;
    private readonly HashSet<string> distinctNames = new(StringComparer.Ordinal);
    private readonly List<string> sample = [];

    public UnmatchedNameReport(int sampleSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sampleSize);
        this.sampleSize = sampleSize;
    }

    /// <summary>The number of distinct names added.</summary>
    public int Count => distinctNames.Count;

    /// <summary>The first names added, in arrival order, at most the configured sample size.</summary>
    public IReadOnlyList<string> Sample => sample;

    public void Add(string marketHashName)
    {
        ArgumentNullException.ThrowIfNull(marketHashName);

        if (distinctNames.Add(marketHashName) && sample.Count < sampleSize)
        {
            sample.Add(marketHashName);
        }
    }

    /// <summary>Writes one warning with the count and the sample when at least one name is unmatched.</summary>
    public void Log(ILogger logger, string connectorName)
    {
        ArgumentNullException.ThrowIfNull(logger);

        if (Count == 0)
        {
            return;
        }

        LogUnmatchedNames(logger, connectorName, Count, sample.Count, string.Join("; ", sample), null);
    }
}
