namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <summary>
/// The hours each connector read since the site started, so that a poll requests only new ones: a published hour never changes.
/// After a restart they are requested again. A singleton; the polling job of one connector never runs twice at once.
/// </summary>
public sealed class PathOfExileHourStore
{
    private readonly Lock gate = new();
    private readonly Dictionary<string, (string League, SortedDictionary<DateTime, PathOfExileHour> Hours)> connectors = new(StringComparer.Ordinal);

    /// <summary>The stored hours of the league from <paramref name="firstHourUtc"/> on, newest first. Older hours and those of another league are dropped.</summary>
    public IReadOnlyList<PathOfExileHour> Read(string connectorName, string league, DateTime firstHourUtc)
    {
        lock (gate)
        {
            if (!connectors.TryGetValue(connectorName, out (string League, SortedDictionary<DateTime, PathOfExileHour> Hours) stored) || stored.League != league)
            {
                stored = (league, []);
                connectors[connectorName] = stored;
            }

            foreach (DateTime expired in stored.Hours.Keys.Where(hour => hour < firstHourUtc).ToList())
            {
                stored.Hours.Remove(expired);
            }

            return [.. stored.Hours.Values.Reverse()];
        }
    }

    /// <summary>Adds an hour of the league that <see cref="Read"/> was last called with.</summary>
    public void Add(string connectorName, PathOfExileHour hour)
    {
        ArgumentNullException.ThrowIfNull(hour);
        lock (gate)
        {
            connectors[connectorName].Hours[hour.StartsAtUtc] = hour;
        }
    }
}
