using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.UrlRedirects;

namespace VirtualEconomyIndex.Web.Seo.Redirects;

/// <summary>
/// Keeps every redirect rule in an ordinal dictionary, read again through <see cref="IRedirectsQuery"/> when the copy is
/// older than <see cref="RedirectsOptions.CacheSeconds"/>. Chains inside the table are followed (at most
/// <see cref="RedirectResolver.MaximumHops"/> rules) so that every entry points at a final path; a loop, a chain that is
/// too long and a malformed rule are dropped. A failed read keeps the previous table; the failed attempt also counts as the
/// last attempt, so a failing database is asked at most once per interval.
/// </summary>
public sealed partial class RedirectTable(
    IServiceScopeFactory serviceScopeFactory,
    TimeProvider timeProvider,
    IOptions<RedirectsOptions> options,
    ILogger<RedirectTable> logger) : IRedirectTable
{
    private readonly object loadGate = new();
    private volatile Dictionary<string, RedirectEntry> entries = new(StringComparer.Ordinal);
    private long lastAttemptUtcTicks = long.MinValue;

    public bool TryGet(string normalisedPath, out RedirectEntry entry)
    {
        ArgumentNullException.ThrowIfNull(normalisedPath);

        if (IsStale())
        {
            Reload();
        }

        return entries.TryGetValue(normalisedPath, out entry!);
    }

    private bool IsStale()
    {
        var lastAttempt = Volatile.Read(ref lastAttemptUtcTicks);
        if (lastAttempt == long.MinValue)
        {
            return true;
        }

        var interval = TimeSpan.FromSeconds(options.Value.CacheSeconds);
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
                var rules = LoadRulesAsync(CancellationToken.None).GetAwaiter().GetResult();
                entries = Resolve(rules);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogReloadFailed(exception);
            }
        }
    }

    private async Task<IReadOnlyDictionary<string, RedirectRule>> LoadRulesAsync(CancellationToken cancellationToken)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var redirectsQuery = scope.ServiceProvider.GetRequiredService<IRedirectsQuery>();
        var readModel = await redirectsQuery.GetAsync(cancellationToken);
        return readModel.RulesByFromPath;
    }

    private Dictionary<string, RedirectEntry> Resolve(IReadOnlyDictionary<string, RedirectRule> rules)
    {
        var resolved = new Dictionary<string, RedirectEntry>(StringComparer.Ordinal);
        foreach (var (fromPath, rule) in rules)
        {
            var resolution = RedirectResolver.Resolve(rules, fromPath);
            if (resolution is null)
            {
                LogRuleDropped(fromPath, rule.ToPath ?? string.Empty);
                continue;
            }

            if (rule.ToPath is not null && resolution.ToPath is not null && !string.Equals(rule.ToPath, resolution.ToPath, StringComparison.Ordinal))
            {
                LogChainFound(fromPath, rule.ToPath, resolution.ToPath);
            }

            resolved[fromPath] = new RedirectEntry(resolution.ToPath, resolution.StatusCode);
        }

        return resolved;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The redirect rules could not be read; the previous redirect table is kept.")]
    private partial void LogReloadFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The redirect from {FromPath} to {ToPath} was dropped: it loops, is longer than the permitted chain or is malformed.")]
    private partial void LogRuleDropped(string fromPath, string toPath);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The redirect from {FromPath} to {ToPath} is a chain; it now points at the final path {FinalPath}.")]
    private partial void LogChainFound(string fromPath, string toPath, string finalPath);
}
