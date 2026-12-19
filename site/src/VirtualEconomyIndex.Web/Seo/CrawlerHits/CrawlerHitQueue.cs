using System.Diagnostics.CodeAnalysis;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// The bounded in-memory queue of crawler requests between two flushes (<c>CrawlerLogs:Recorder:QueueCapacity</c>). A
/// request never waits on it: when it is full the entry is dropped and counted.
/// </summary>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "The name is fixed by task SEO-038 and architecture section 9.7.")]
public sealed class CrawlerHitQueue
{
    private readonly Channel<CrawlerHitEntry> channel;
    private long droppedCount;

    public CrawlerHitQueue(IOptions<CrawlerHitRecorderOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        channel = Channel.CreateBounded<CrawlerHitEntry>(new BoundedChannelOptions(options.Value.QueueCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
        });
    }

    /// <summary>Adds the entry, or returns false and counts the drop when the queue is full.</summary>
    public bool TryEnqueue(CrawlerHitEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (channel.Writer.TryWrite(entry))
        {
            return true;
        }

        Interlocked.Increment(ref droppedCount);
        return false;
    }

    /// <summary>Takes every entry queued now.</summary>
    public IReadOnlyList<CrawlerHitEntry> Drain()
    {
        var entries = new List<CrawlerHitEntry>();
        while (channel.Reader.TryRead(out var entry))
        {
            entries.Add(entry);
        }

        return entries;
    }

    /// <summary>Returns the entries dropped since the last call and starts counting again.</summary>
    public long TakeDroppedCount() => Interlocked.Exchange(ref droppedCount, 0);
}
