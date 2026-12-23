using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>Counts by server, because every request comes from the few addresses of Discord.</summary>
public sealed class DiscordCommandLimiter(IOptions<DiscordBotOptions> options) : IDisposable
{
    private readonly PartitionedRateLimiter<string> commands = PerMinute(options.Value.CommandsPerServerPerMinute);
    private readonly PartitionedRateLimiter<string> suggestions = PerMinute(options.Value.SuggestionsPerServerPerMinute);

    public bool Allows(DiscordInteraction interaction)
    {
        ArgumentNullException.ThrowIfNull(interaction);
        var limiter = interaction.Type == DiscordInteraction.Suggestions ? suggestions : commands;
        using var lease = limiter.AttemptAcquire(interaction.LimitKey);
        return lease.IsAcquired;
    }

    public void Dispose()
    {
        commands.Dispose();
        suggestions.Dispose();
    }

    private static PartitionedRateLimiter<string> PerMinute(int permits) => PartitionedRateLimiter.Create<string, string>(key =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
}
