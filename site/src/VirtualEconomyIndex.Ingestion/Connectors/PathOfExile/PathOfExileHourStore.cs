namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <summary>
/// The hours read since the site started, so that a poll requests only new ones: a published hour never changes. After a
/// restart they are requested again. A singleton; the polling job never runs twice at once.
/// </summary>
public sealed class PathOfExileHourStore
{
    private readonly Lock gate = new();
    private readonly SortedDictionary<DateTime, PathOfExileHour> hours = [];
    private string league = string.Empty;

    /// <summary>The stored hours of the league from <paramref name="firstHourUtc"/> on, newest first. Older hours and those of another league are dropped.</summary>
    public IReadOnlyList<PathOfExileHour> Read(string currentLeague, DateTime firstHourUtc)
    {
        lock (gate)
        {
            if (league != currentLeague)
            {
                hours.Clear();
                league = currentLeague;
            }

            foreach (DateTime expired in hours.Keys.Where(hour => hour < firstHourUtc).ToList())
            {
                hours.Remove(expired);
            }

            return [.. hours.Values.Reverse()];
        }
    }

    public void Add(PathOfExileHour hour)
    {
        ArgumentNullException.ThrowIfNull(hour);
        lock (gate)
        {
            hours[hour.StartsAtUtc] = hour;
        }
    }
}
