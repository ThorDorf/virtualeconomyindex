using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.SteamInventory;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>
/// The line of the waiting visitors. One inventory after the other is read, as fast as <c>Connectors:SteamInventory:RateLimit</c>
/// allows and no faster, however many people come. When Steam refuses all the same, everybody keeps their place until the pause is over.
/// </summary>
public sealed partial class MySteamItemsLine(
    MySteamItemsStore store,
    MySteamItemsReader reader,
    ConnectorPauseRegistry pauses,
    ConnectorRateLimiterRegistry limiters,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<MySteamItemsOptions> options,
    IServiceScopeFactory scopes,
    TimeProvider timeProvider,
    ILogger<MySteamItemsLine> logger) : BackgroundService
{
    private static readonly TimeSpan LookEvery = TimeSpan.FromMilliseconds(250);

    public bool IsFull => store.GetLine().Count >= options.Value.MaximumLineLength;

    /// <summary>The place in the line, 1 for the next, and about how many seconds are left. The visitor counts as present.</summary>
    public (int Place, int Seconds) GetPlace(MySteamItemsRead read)
    {
        ArgumentNullException.ThrowIfNull(read);
        read.LastSeenAt = timeProvider.GetUtcNow();
        var ahead = store.GetLine().TakeWhile(other => other != read).ToList();
        var requests = ahead.Append(read).Sum(RequestsLeft);
        var rate = connectorOptions.Get(SteamInventoryClient.ConnectorName).RateLimit;
        var free = limiters.For(SteamInventoryClient.ConnectorName).GetStatistics()?.CurrentAvailablePermits ?? 0;
        var seconds = Math.Max(0, requests - free) * (double)rate.PeriodSeconds / rate.TokensPerPeriod;
        if (pauses.IsPaused(SteamInventoryClient.ConnectorName, out var resumeAtUtc))
        {
            seconds += (resumeAtUtc - timeProvider.GetUtcNow().UtcDateTime).TotalSeconds;
        }

        return (ahead.Count + 1, (int)Math.Ceiling(seconds));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(LookEvery, timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (pauses.IsPaused(SteamInventoryClient.ConnectorName, out _) || store.GetLine() is not [var next, ..])
            {
                continue;
            }

            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await reader.StepAsync(next, scope.ServiceProvider.GetRequiredService<MySteamItemsPrices>(), stoppingToken);
            }
#pragma warning disable CA1031 // One inventory that cannot be read must not stop the line.
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogStepFailed(exception);
                next.State = MySteamItemsState.SteamUnavailable;
            }
        }
    }

    private int RequestsLeft(MySteamItemsRead read) =>
        (read.SteamIdentifier is null ? 1 : 0)
        + (read.IsEveryGameWanted ? options.Value.GameSlugs.Count - read.Games.Count : Math.Max(1, options.Value.ExpectedReads - read.Games.Count));

    [LoggerMessage(Level = LogLevel.Error, Message = "A step of the line of Steam inventories failed.")]
    private partial void LogStepFailed(Exception exception);
}
