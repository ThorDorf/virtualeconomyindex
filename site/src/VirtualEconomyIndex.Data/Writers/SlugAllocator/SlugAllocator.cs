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

    private async Task<Slug> InTransactionAsync(Func<Task<Slug>> work, CancellationToken cancellationToken)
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
