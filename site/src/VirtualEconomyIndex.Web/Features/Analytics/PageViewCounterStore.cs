using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Counted page views per Coordinated Universal Time day, held in memory until the flusher takes them. Updates use
/// <see cref="Interlocked"/>; nothing about a request is stored, only the day and the number.
/// </summary>
public sealed class PageViewCounterStore
{
    private readonly ConcurrentDictionary<DateOnly, StrongBox<long>> totals = new();

    /// <summary>Adds <paramref name="count"/> views to <paramref name="day"/>.</summary>
    public void Add(DateOnly day, long count)
    {
        if (count < 1)
        {
            return;
        }

        var box = totals.GetOrAdd(day, static _ => new StrongBox<long>());
        Interlocked.Add(ref box.Value, count);
    }

    /// <summary>Returns the views held for <paramref name="day"/> without taking them.</summary>
    public long Peek(DateOnly day) => totals.TryGetValue(day, out var box) ? Interlocked.Read(ref box.Value) : 0;

    /// <summary>Takes every non-zero total, in day order, and resets each to zero.</summary>
    public IReadOnlyList<KeyValuePair<DateOnly, long>> Take()
    {
        var taken = new List<KeyValuePair<DateOnly, long>>();
        foreach (var (day, box) in totals)
        {
            var count = Interlocked.Exchange(ref box.Value, 0);
            if (count > 0)
            {
                taken.Add(new KeyValuePair<DateOnly, long>(day, count));
            }
        }

        taken.Sort(static (left, right) => left.Key.CompareTo(right.Key));
        return taken;
    }
}
