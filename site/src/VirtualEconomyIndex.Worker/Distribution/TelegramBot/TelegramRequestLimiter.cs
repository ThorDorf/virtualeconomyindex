using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Distribution.TelegramBot;

/// <summary>Counts by person, because every request comes from the few addresses of Telegram.</summary>
public sealed class TelegramRequestLimiter(IOptions<TelegramBotOptions> options) : IDisposable
{
    private readonly PartitionedRateLimiter<long> requests = PartitionedRateLimiter.Create<long, long>(person =>
        RateLimitPartition.GetFixedWindowLimiter(person, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = options.Value.RequestsPerPersonPerMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));

    public bool Allows(long person)
    {
        using var lease = requests.AttemptAcquire(person);
        return lease.IsAcquired;
    }

    public void Dispose() => requests.Dispose();
}
