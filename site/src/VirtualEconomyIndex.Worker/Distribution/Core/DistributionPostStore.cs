using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Worker.Distribution.Core;

internal sealed class DistributionPostStore(VirtualEconomyIndexDbContext context) : IDistributionPostStore
{
    public Task<bool> IsPausedAsync(CancellationToken cancellationToken) =>
        context.Set<OperationalFlag>().AsNoTracking()
            .AnyAsync(flag => flag.FlagName == OperationalFlagNames.DistributionPaused && flag.IsSet, cancellationToken);

    /// <summary>Only the job runner writes here, one call at a time, so reading the keys first is enough; the unique key is the last guard.</summary>
    public async Task<int> AddAsync(IReadOnlyList<DistributionPost> posts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(posts);
        var keys = posts.Select(post => post.DeduplicationKey).ToList();
        var known = await context.Set<DistributionPost>().AsNoTracking()
            .Where(post => keys.Contains(post.DeduplicationKey))
            .Select(post => post.DeduplicationKey)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var added = posts.Where(post => !known.Contains(post.DeduplicationKey)).ToList();
        context.Set<DistributionPost>().AddRange(added);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return added.Count;
    }

    public async Task<IReadOnlyList<DistributionPost>> GetDueAsync(DateTime nowUtc, CancellationToken cancellationToken) =>
        await context.Set<DistributionPost>()
            .Where(post => post.State == DistributionPostState.Draft && post.ScheduledAtUtc <= nowUtc)
            .OrderBy(post => post.ScheduledAtUtc).ThenBy(post => post.Identifier)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

    public Task<int> CountSentSinceAsync(string channelName, DateTime sinceUtc, CancellationToken cancellationToken) =>
        context.Set<DistributionPost>().AsNoTracking()
            .CountAsync(post => post.ChannelName == channelName && post.SentAtUtc >= sinceUtc, cancellationToken);

    public Task<DateTime?> GetLastSentAtAsync(string channelName, CancellationToken cancellationToken) =>
        context.Set<DistributionPost>().AsNoTracking()
            .Where(post => post.ChannelName == channelName && post.SentAtUtc != null)
            .MaxAsync(post => post.SentAtUtc, cancellationToken);

    public async Task<IReadOnlyList<string>> GetKeysSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken) =>
        await context.Set<DistributionPost>().AsNoTracking()
            .Where(post => post.CreatedAtUtc >= sinceUtc)
            .OrderBy(post => post.Identifier)
            .Select(post => post.DeduplicationKey)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
