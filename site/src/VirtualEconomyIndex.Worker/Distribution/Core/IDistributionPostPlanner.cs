namespace VirtualEconomyIndex.Worker.Distribution.Core;

/// <summary>Turns one piece of news into one waiting post per channel.</summary>
public interface IDistributionPostPlanner
{
    /// <summary>True when at least one channel is switched on and has its login.</summary>
    bool HasChannel { get; }

    /// <summary>Stores the picture and the posts; returns the number of posts.</summary>
    Task<int> PlanAsync(DistributionPostContent content, CancellationToken cancellationToken);

    /// <summary>Deletes pictures older than <c>Distribution:Limits:ImageRetentionDays</c>.</summary>
    void DeleteOldImages();
}
