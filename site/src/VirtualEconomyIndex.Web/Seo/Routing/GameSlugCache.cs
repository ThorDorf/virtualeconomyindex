using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Seo.Routing;

/// <summary>
/// Keeps the released game slugs in an ordinal set. The set is read again through <see cref="IGameListQuery"/> when the
/// copy is older than <see cref="RoutingOptions.GameSlugCacheSeconds"/>. A failed read keeps the previous set; the failed
/// attempt also counts as the last attempt, so a failing database is asked at most once per interval.
/// </summary>
public sealed partial class GameSlugCache(
    IServiceScopeFactory serviceScopeFactory,
    TimeProvider timeProvider,
    IOptions<RoutingOptions> options,
    ILogger<GameSlugCache> logger) : IGameSlugCache
{
    private readonly object loadGate = new();
    private volatile HashSet<string> slugs = new(StringComparer.Ordinal);
    private long lastAttemptUtcTicks = long.MinValue;

    public bool Contains(string slug)
    {
        ArgumentNullException.ThrowIfNull(slug);

        if (IsStale())
        {
            Reload();
        }

        return slugs.Contains(slug);
    }

    private bool IsStale()
    {
        var lastAttempt = Volatile.Read(ref lastAttemptUtcTicks);
        if (lastAttempt == long.MinValue)
        {
            return true;
        }

        var interval = TimeSpan.FromSeconds(options.Value.GameSlugCacheSeconds);
        return timeProvider.GetUtcNow().UtcTicks - lastAttempt >= interval.Ticks;
    }

    private void Reload()
    {
        lock (loadGate)
        {
            if (!IsStale())
            {
                return;
            }

            Volatile.Write(ref lastAttemptUtcTicks, timeProvider.GetUtcNow().UtcTicks);
            try
            {
                slugs = LoadSlugsAsync(CancellationToken.None).GetAwaiter().GetResult();
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogReloadFailed(exception);
            }
        }
    }

    private async Task<HashSet<string>> LoadSlugsAsync(CancellationToken cancellationToken)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var gameListQuery = scope.ServiceProvider.GetRequiredService<IGameListQuery>();
        var readModel = await gameListQuery.GetAsync(cancellationToken);
        return readModel.Games.Select(game => game.Slug).ToHashSet(StringComparer.Ordinal);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The game slugs could not be read; the previous set of game slugs is kept.")]
    private partial void LogReloadFailed(Exception exception);
}
