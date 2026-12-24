using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Counts per Coordinated Universal Time day and source key, held in memory until the flusher takes them. Updates use
/// <see cref="Interlocked"/>; nothing about a request is stored, only the day, the key and the number.
/// </summary>
public sealed class PageViewCounterStore
{
    private readonly ConcurrentDictionary<(DateOnly Day, string SourceKey), StrongBox<long>> totals = new();

    /// <summary>Adds <paramref name="count"/> to the total of <paramref name="day"/> and <paramref name="sourceKey"/>.</summary>
    public void Add(DateOnly day, string sourceKey, long count)
    {
        if (count < 1)
        {
            return;
        }

        var box = totals.GetOrAdd((day, sourceKey), static _ => new StrongBox<long>());
        Interlocked.Add(ref box.Value, count);
    }

    /// <summary>Returns the count held for <paramref name="day"/> and <paramref name="sourceKey"/> without taking it.</summary>
    public long Peek(DateOnly day, string sourceKey) => totals.TryGetValue((day, sourceKey), out var box) ? Interlocked.Read(ref box.Value) : 0;

    /// <summary>Takes every non-zero total, in day and key order, and resets each to zero.</summary>
    public IReadOnlyList<(DateOnly Day, string SourceKey, long Count)> Take()
    {
        var taken = new List<(DateOnly Day, string SourceKey, long Count)>();
        var newestDay = totals.IsEmpty ? default : totals.Keys.Max(static key => key.Day);
        foreach (var ((day, sourceKey), box) in totals)
        {
            var count = Interlocked.Exchange(ref box.Value, 0);
            if (count > 0)
            {
                taken.Add((day, sourceKey, count));
            }
            else if (day < newestDay)
            {
                // A finished day gets no more counts, and there is one key per page that was opened.
                totals.TryRemove((day, sourceKey), out _);
            }
        }

        taken.Sort(static (left, right) => left.Day != right.Day
            ? left.Day.CompareTo(right.Day)
            : string.CompareOrdinal(left.SourceKey, right.SourceKey));
        return taken;
    }
}
