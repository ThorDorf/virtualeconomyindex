using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Seo.Routing;

/// <summary>
/// Keeps the released game slugs, with the currency of each game, in an ordinal map. The map is read again through <see cref="IGameListQuery"/> when the
/// copy is older than <see cref="RoutingOptions.GameSlugCacheSeconds"/>. A failed read keeps the previous map; the failed
/// attempt also counts as the last attempt, so a failing database is asked at most once per interval. Until a first read
/// succeeds every slug is let through, and a currency is never guessed: it is read at once, or the page fails.
/// </summary>
public sealed partial class GameSlugCache(
    IServiceScopeFactory serviceScopeFactory,
    TimeProvider timeProvider,
    IOptions<RoutingOptions> options,
    ILogger<GameSlugCache> logger) : IGameSlugCache
{
    private readonly object loadGate = new();
    private volatile Dictionary<string, string?>? currencyCodesBySlug;
    private long lastAttemptUtcTicks = long.MinValue;

    public bool Contains(string slug)
    {
        ArgumentNullException.ThrowIfNull(slug);

        if (IsStale())
        {
            Reload();
        }

        // Without any map the answer is unknown. A "no" would be a 404 that search engines and the output cache may keep, so the
        // page decides: it asks the database itself and answers with an error while the database does not.
        return currencyCodesBySlug?.ContainsKey(slug) ?? true;
    }

    public string? GetCurrencyCode(string slug)
    {
        ArgumentNullException.ThrowIfNull(slug);

        if (IsStale())
        {
            Reload();
        }

        // Without any map, null would mean dollars: gold of a game stood as dollars in the output cache after a start on which the first
        // read failed. An error is not cached.
        return (currencyCodesBySlug ?? LoadMissingMap()).GetValueOrDefault(slug);
    }

    private Dictionary<string, string?> LoadMissingMap()
    {
        lock (loadGate)
        {
            return currencyCodesBySlug ??= LoadSlugsAsync(CancellationToken.None).GetAwaiter().GetResult();
        }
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

            // A refresh lets other requests go on with the previous set. The first load has no previous set, so they wait for it:
            // otherwise every game page answers 404 while the application starts.
            var isFirstLoad = Volatile.Read(ref lastAttemptUtcTicks) == long.MinValue;
            if (!isFirstLoad)
            {
                Volatile.Write(ref lastAttemptUtcTicks, timeProvider.GetUtcNow().UtcTicks);
            }

            try
            {
                currencyCodesBySlug = LoadSlugsAsync(CancellationToken.None).GetAwaiter().GetResult();
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogReloadFailed(exception);
            }
            finally
            {
                if (isFirstLoad)
                {
                    Volatile.Write(ref lastAttemptUtcTicks, timeProvider.GetUtcNow().UtcTicks);
                }
            }
        }
    }

    private async Task<Dictionary<string, string?>> LoadSlugsAsync(CancellationToken cancellationToken)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var gameListQuery = scope.ServiceProvider.GetRequiredService<IGameListQuery>();
        var readModel = await gameListQuery.GetAsync(cancellationToken);
        return readModel.Games.ToDictionary(game => game.Slug, game => game.NativeCurrencyCode, StringComparer.Ordinal);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The game slugs could not be read; the previous set of game slugs is kept.")]
    private partial void LogReloadFailed(Exception exception);
}
