namespace VirtualEconomyIndex.Ingestion.GameUpdates;

/// <summary>Returns the newest official news posts of one game (architecture section 4.2, <c>GameUpdateMonitorJob</c>).</summary>
public interface IGameNewsFeedSource
{
    /// <summary>Returns the official posts of the newest page, newest first; an empty list when the game has no configured source.</summary>
    Task<IReadOnlyList<GameNewsPost>> GetLatestAsync(string gameSlug, CancellationToken cancellationToken);
}
