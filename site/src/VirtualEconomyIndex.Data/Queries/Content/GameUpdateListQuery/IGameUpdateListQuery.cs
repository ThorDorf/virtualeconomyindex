namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>The newest published updates and the upcoming events of a game (data model section 7, row <c>GameUpdateList</c>).</summary>
public interface IGameUpdateListQuery
{
    /// <summary>
    /// Returns the newest published updates (at most <paramref name="limit"/>, newest first) and the upcoming events (at most
    /// <paramref name="limit"/>, soonest first) of a game. Returns <c>null</c> when the game does not exist; a game without
    /// updates returns empty lists. <paramref name="limit"/> is from 1 to 50.
    /// </summary>
    Task<GameUpdateListReadModel?> GetAsync(string gameSlug, int limit, CancellationToken cancellationToken);
}
