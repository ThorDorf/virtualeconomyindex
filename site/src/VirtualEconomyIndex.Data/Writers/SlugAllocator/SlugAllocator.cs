using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Domain.Slugs;
using VirtualEconomyIndex.Domain.UrlRedirects;

namespace VirtualEconomyIndex.Data.Writers;

internal sealed partial class SlugAllocator : ISlugAllocator
{
    private const short MovedPermanently = 301;

    /// <summary>The most values one statement of <see cref="AllocateManyAsync"/> compares with <c>IN</c>.</summary>
    private const int QueryChunkSize = 500;

    private readonly VirtualEconomyIndexDbContext context;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<SlugAllocator> logger;

    public SlugAllocator(VirtualEconomyIndexDbContext context, TimeProvider timeProvider, ILogger<SlugAllocator> logger)
    {
        this.context = context;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    public async Task<Slug> AllocateAsync(
        string scopeKey,
        string displayName,
        string entityType,
        int entityIdentifier,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scopeKey);
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);

        return await InTransactionAsync(
            () => AllocateCoreAsync(scopeKey, displayName, entityType, entityIdentifier, cancellationToken),
            cancellationToken);
    }

    public async Task<IReadOnlyList<Slug>> AllocateManyAsync(
        string scopeKey,
        string entityType,
        IReadOnlyList<SlugRequest> requests,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scopeKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentNullException.ThrowIfNull(requests);
        foreach (var request in requests)
        {
            ArgumentNullException.ThrowIfNull(request, nameof(requests));
            ArgumentNullException.ThrowIfNull(request.DisplayName, nameof(requests));
        }

        if (requests.Count == 0)
        {
            return [];
        }

        return await InTransactionAsync(
            () => AllocateManyCoreAsync(scopeKey, entityType, requests, cancellationToken),
            cancellationToken);
    }

    public async Task<Slug> RenameAsync(
        string scopeKey,
        string entityType,
        int entityIdentifier,
        string newDisplayName,
        IReadOnlyList<RedirectRule> redirects,
        string reason,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scopeKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentNullException.ThrowIfNull(newDisplayName);
        ArgumentNullException.ThrowIfNull(redirects);
        ArgumentNullException.ThrowIfNull(reason);

        foreach (var rule in redirects)
        {
            if (string.IsNullOrEmpty(rule.FromPath) || string.IsNullOrEmpty(rule.ToPath)
                || string.Equals(rule.FromPath, rule.ToPath, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    $"A redirect needs a source and a different target; got '{rule.FromPath}' to '{rule.ToPath}'.",
                    nameof(redirects));
            }
        }

        return await InTransactionAsync(
            () => RenameCoreAsync(scopeKey, entityType, entityIdentifier, newDisplayName, redirects, reason, cancellationToken),
            cancellationToken);
    }

    private async Task<Slug> RenameCoreAsync(
        string scopeKey,
        string entityType,
        int entityIdentifier,
        string newDisplayName,
        IReadOnlyList<RedirectRule> redirects,
        string reason,
        CancellationToken cancellationToken)
    {
        var current = await context.Set<SlugRecord>()
            .SingleOrDefaultAsync(
                record => record.ScopeKey == scopeKey
                    && record.EntityType == entityType
                    && record.EntityIdentifier == entityIdentifier
                    && record.IsCurrent,
                cancellationToken)
            ?? throw new InvalidOperationException(
                $"Entity {entityType} {entityIdentifier} has no current slug in scope '{scopeKey}'.");

        var generated = SlugGenerator.Generate(newDisplayName, entityType, entityIdentifier);
        if (string.Equals(generated.Value, current.Slug, StringComparison.Ordinal))
        {
            return generated;
        }

        current.IsCurrent = false;
        await context.SaveChangesAsync(cancellationToken);

        var slug = await AllocateCoreAsync(scopeKey, newDisplayName, entityType, entityIdentifier, cancellationToken);

        var redirectSet = context.Set<UrlRedirect>();
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var fromPaths = redirects.Select(rule => rule.FromPath).ToList();

        // Re-point existing redirects first so no chain is created, then upsert the new rules.
        var existingToPointAtRules = await redirectSet
            .Where(redirect => redirect.ToPath != null && fromPaths.Contains(redirect.ToPath))
            .ToListAsync(cancellationToken);
        var targetByFromPath = redirects.ToDictionary(rule => rule.FromPath, rule => rule.ToPath!, StringComparer.Ordinal);
        foreach (var redirect in existingToPointAtRules)
        {
            redirect.ToPath = targetByFromPath[redirect.ToPath!];
        }

        var existingForRules = await redirectSet
            .Where(redirect => fromPaths.Contains(redirect.FromPath))
            .ToDictionaryAsync(redirect => redirect.FromPath, StringComparer.Ordinal, cancellationToken);
        foreach (var rule in redirects)
        {
            if (existingForRules.TryGetValue(rule.FromPath, out var existing))
            {
                existing.ToPath = rule.ToPath;
                existing.StatusCode = MovedPermanently;
                existing.Reason = reason;
            }
            else
            {
                redirectSet.Add(new UrlRedirect
                {
                    CreatedAtUtc = now,
                    FromPath = rule.FromPath,
                    ToPath = rule.ToPath,
                    StatusCode = MovedPermanently,
                    Reason = reason,
                });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        LogRenamed(logger, entityType, entityIdentifier, scopeKey, current.Slug, slug.Value, redirects.Count);
        return slug;
    }

    private async Task<Slug> AllocateCoreAsync(
        string scopeKey,
        string displayName,
        string entityType,
        int entityIdentifier,
        CancellationToken cancellationToken)
    {
        var slugs = context.Set<SlugRecord>();

        var existing = await slugs
            .Where(record => record.ScopeKey == scopeKey
                && record.EntityType == entityType
                && record.EntityIdentifier == entityIdentifier
                && record.IsCurrent)
            .Select(record => record.Slug)
            .SingleOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            return new Slug(existing);
        }

        var baseSlug = SlugGenerator.Generate(displayName, entityType, entityIdentifier);
        var isRootCategoryScope = RootCategoryScope().IsMatch(scopeKey);
        var candidate = baseSlug;
        for (var number = 2; ; number++)
        {
            var isReserved = isRootCategoryScope && SlugGenerator.IsReservedTopLevelCategorySlug(candidate);
            if (!isReserved)
            {
                var candidateText = candidate.Value;
                var isTaken = await slugs.AnyAsync(
                    record => record.ScopeKey == scopeKey && record.Slug == candidateText,
                    cancellationToken);
                if (!isTaken)
                {
                    break;
                }
            }

            candidate = SlugGenerator.WithSuffix(baseSlug, number);
        }

        slugs.Add(new SlugRecord
        {
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
            ScopeKey = scopeKey,
            Slug = candidate.Value,
            EntityType = entityType,
            EntityIdentifier = entityIdentifier,
            IsCurrent = true,
        });
        await context.SaveChangesAsync(cancellationToken);
        return candidate;
    }

    /// <summary>
    /// Reads the current slugs of the requested entities in one statement, then checks candidate slugs in rounds of one
    /// statement each and replays the one-by-one allocation in memory. A request whose next candidate has not been
    /// checked yet doubles its window of candidates for the next round, so the number of rounds grows with the logarithm
    /// of the longest run of suffixes, not with the number of requests. The new rows are written with one save.
    /// </summary>
    private async Task<IReadOnlyList<Slug>> AllocateManyCoreAsync(
        string scopeKey,
        string entityType,
        IReadOnlyList<SlugRequest> requests,
        CancellationToken cancellationToken)
    {
        var slugs = context.Set<SlugRecord>();
        var identifiers = requests.Select(request => request.EntityIdentifier).Distinct().ToList();
        var currentByIdentifier = new Dictionary<int, string>();
        foreach (var chunk in identifiers.Chunk(QueryChunkSize))
        {
            var rows = await slugs
                .Where(record => record.ScopeKey == scopeKey
                    && record.EntityType == entityType
                    && chunk.Contains(record.EntityIdentifier)
                    && record.IsCurrent)
                .Select(record => new { record.EntityIdentifier, record.Slug })
                .ToListAsync(cancellationToken);
            foreach (var row in rows)
            {
                if (!currentByIdentifier.TryAdd(row.EntityIdentifier, row.Slug))
                {
                    throw new InvalidOperationException(
                        $"Entity {entityType} {row.EntityIdentifier} has more than one current slug in scope '{scopeKey}'.");
                }
            }
        }

        var isRootCategoryScope = RootCategoryScope().IsMatch(scopeKey);
        var baseSlugs = requests
            .Select(request => SlugGenerator.Generate(request.DisplayName, entityType, request.EntityIdentifier))
            .ToArray();
        var windows = Enumerable.Repeat(1, requests.Count).ToArray();
        var checkedCandidates = new HashSet<string>(StringComparer.Ordinal);
        var takenCandidates = new HashSet<string>(StringComparer.Ordinal);

        while (true)
        {
            var toCheck = new List<string>();
            for (var index = 0; index < requests.Count; index++)
            {
                if (currentByIdentifier.ContainsKey(requests[index].EntityIdentifier))
                {
                    continue;
                }

                for (var number = 1; number <= windows[index]; number++)
                {
                    var candidate = Candidate(baseSlugs[index], number);
                    var isReserved = isRootCategoryScope && SlugGenerator.IsReservedTopLevelCategorySlug(candidate);
                    if (!isReserved && checkedCandidates.Add(candidate.Value))
                    {
                        toCheck.Add(candidate.Value);
                    }
                }
            }

            foreach (var chunk in toCheck.Chunk(QueryChunkSize))
            {
                var taken = await slugs
                    .Where(record => record.ScopeKey == scopeKey && chunk.Contains(record.Slug))
                    .Select(record => record.Slug)
                    .ToListAsync(cancellationToken);
                takenCandidates.UnionWith(taken);
            }

            var replay = Replay(requests, baseSlugs, windows, currentByIdentifier, isRootCategoryScope, checkedCandidates, takenCandidates);
            if (replay is null)
            {
                continue;
            }

            var createdAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            foreach (var (entityIdentifier, slug) in replay.Value.Created)
            {
                slugs.Add(new SlugRecord
                {
                    CreatedAtUtc = createdAtUtc,
                    ScopeKey = scopeKey,
                    Slug = slug.Value,
                    EntityType = entityType,
                    EntityIdentifier = entityIdentifier,
                    IsCurrent = true,
                });
            }

            if (replay.Value.Created.Count > 0)
            {
                await context.SaveChangesAsync(cancellationToken);
            }

            return replay.Value.Slugs;
        }
    }

    /// <summary>
    /// Replays <see cref="AllocateCoreAsync"/> once per request in order, with what is known of the scope. Returns null,
    /// after widening the window of every request that reached an unchecked candidate, when the result is not certain yet.
    /// </summary>
    private static (Slug[] Slugs, List<(int EntityIdentifier, Slug Slug)> Created)? Replay(
        IReadOnlyList<SlugRequest> requests,
        Slug[] baseSlugs,
        int[] windows,
        Dictionary<int, string> currentByIdentifier,
        bool isRootCategoryScope,
        HashSet<string> checkedCandidates,
        HashSet<string> takenCandidates)
    {
        var result = new Slug[requests.Count];
        var created = new List<(int EntityIdentifier, Slug Slug)>();
        var allocatedByIdentifier = currentByIdentifier.ToDictionary(pair => pair.Key, pair => new Slug(pair.Value));
        var allocatedInThisCall = new HashSet<string>(StringComparer.Ordinal);
        var isCertain = true;

        for (var index = 0; index < requests.Count; index++)
        {
            var entityIdentifier = requests[index].EntityIdentifier;
            if (allocatedByIdentifier.TryGetValue(entityIdentifier, out var allocated))
            {
                result[index] = allocated;
                continue;
            }

            for (var number = 1; ; number++)
            {
                var candidate = Candidate(baseSlugs[index], number);
                if (isRootCategoryScope && SlugGenerator.IsReservedTopLevelCategorySlug(candidate))
                {
                    continue;
                }

                if (!checkedCandidates.Contains(candidate.Value))
                {
                    windows[index] = Math.Max(windows[index], number * 2);
                    isCertain = false;
                    break;
                }

                if (takenCandidates.Contains(candidate.Value) || allocatedInThisCall.Contains(candidate.Value))
                {
                    continue;
                }

                result[index] = candidate;
                allocatedByIdentifier[entityIdentifier] = candidate;
                allocatedInThisCall.Add(candidate.Value);
                created.Add((entityIdentifier, candidate));
                break;
            }
        }

        return isCertain ? (result, created) : null;
    }

    private static Slug Candidate(Slug baseSlug, int number) => number == 1 ? baseSlug : SlugGenerator.WithSuffix(baseSlug, number);

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        if (context.Database.CurrentTransaction is not null)
        {
            return await work();
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    [GeneratedRegex(@"^game:\d+:category:root$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex RootCategoryScope();

    [LoggerMessage(Level = LogLevel.Information, Message = "Renamed {EntityType} {EntityIdentifier} in scope {ScopeKey} from slug {OldSlug} to {NewSlug} with {RedirectCount} redirects.")]
    private static partial void LogRenamed(ILogger logger, string entityType, int entityIdentifier, string scopeKey, string oldSlug, string newSlug, int redirectCount);
}
