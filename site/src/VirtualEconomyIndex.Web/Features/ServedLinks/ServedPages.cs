using System.Collections.Frozen;
using System.Globalization;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Site;

namespace VirtualEconomyIndex.Web.Features.ServedLinks;

/// <summary>
/// Knows which item, case, collection and index pages answer. The set is read once per duration of the item list cache
/// policy and kept in memory, so asking costs a page nothing. Only the first page after a start waits for it: an expired
/// set is still used while one page reads the new one, which grows with every game.
/// </summary>
public sealed partial class ServedPages(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    IConfiguration configuration,
    ILogger<ServedPages> logger) : IDisposable
{
    private const string DurationKey = "Caching:Policies:" + QueryCachePolicyNames.ItemList + ":DurationSeconds";

    private readonly SemaphoreSlim reading = new(1, 1);

    private Snapshot? snapshot;

    /// <summary>
    /// The address to link to: <paramref name="path"/> itself when its page answers or is of another kind, the case page for
    /// an item that is a case, and <c>null</c> when no page answers. Without a database every address is kept.
    /// </summary>
    public async Task<string?> ResolveAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(path);

        if (!EntityPath().IsMatch(path))
        {
            return path;
        }

        var paths = (await GetSnapshotAsync(cancellationToken)).Paths;
        if (paths is null || paths.Contains(path))
        {
            return path;
        }

        var casePath = path.Replace("/items/", "/cases/", StringComparison.Ordinal);
        return paths.Contains(casePath) ? casePath : null;
    }

    public void Dispose() => reading.Dispose();

    private async Task<Snapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        if (snapshot is { } current && current.ExpiresAt > timeProvider.GetUtcNow())
        {
            return current;
        }

        // Another page is reading the new set: this one goes on with the old set.
        if (snapshot is { } expired && reading.CurrentCount == 0)
        {
            return expired;
        }

        await reading.WaitAsync(cancellationToken);
        try
        {
            if (snapshot is { } renewed && renewed.ExpiresAt > timeProvider.GetUtcNow())
            {
                return renewed;
            }

            var paths = await ReadAsync(cancellationToken) ?? snapshot?.Paths;
            var duration = TimeSpan.FromSeconds(int.Parse(configuration[DurationKey]!, CultureInfo.InvariantCulture));
            return snapshot = new Snapshot(paths, timeProvider.GetUtcNow() + duration);
        }
        finally
        {
            reading.Release();
        }
    }

    private async Task<FrozenSet<string>?> ReadAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var paths = await scope.ServiceProvider.GetRequiredService<IServedPathsQuery>().GetAsync(cancellationToken);
            return paths.ToFrozenSet(StringComparer.Ordinal);
        }
#pragma warning disable CA1031 // A page must not fail because of its links.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            LogReadFailed(logger, exception);
            return null;
        }
    }

    [GeneratedRegex("^/(?:[a-z0-9-]+/(?:items|cases|collections)|indexes)/[a-z0-9-]+/$", RegexOptions.CultureInvariant)]
    private static partial Regex EntityPath();

    [LoggerMessage(Level = LogLevel.Warning, Message = "The served pages could not be read; links are not checked until the next attempt.")]
    private static partial void LogReadFailed(ILogger logger, Exception exception);

    private sealed record Snapshot(FrozenSet<string>? Paths, DateTimeOffset ExpiresAt);
}
