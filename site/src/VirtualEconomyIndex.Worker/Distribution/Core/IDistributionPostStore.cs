using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Worker.Distribution.Core;

/// <summary>The log of automatic posts (table <c>distribution_posts</c>) and the pause flag.</summary>
public interface IDistributionPostStore
{
    /// <summary>True while the flag <c>DistributionPaused</c> is set.</summary>
    Task<bool> IsPausedAsync(CancellationToken cancellationToken);

    /// <summary>Adds the posts whose deduplication key is new; returns how many were added.</summary>
    Task<int> AddAsync(IReadOnlyList<DistributionPost> posts, CancellationToken cancellationToken);

    /// <summary>The waiting posts whose time has come, oldest first. The caller changes them and calls <see cref="SaveAsync"/>.</summary>
    Task<IReadOnlyList<DistributionPost>> GetDueAsync(DateTime nowUtc, CancellationToken cancellationToken);

    Task<int> CountSentSinceAsync(string channelName, DateTime sinceUtc, CancellationToken cancellationToken);

    Task<DateTime?> GetLastSentAtAsync(string channelName, CancellationToken cancellationToken);

    /// <summary>The deduplication keys, with the channel at the end, of every post created since a time.</summary>
    Task<IReadOnlyList<string>> GetKeysSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}
