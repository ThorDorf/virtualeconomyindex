namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the data of a game hub page <c>/{game}/</c> (data model section 7, row <c>GameHub</c>).</summary>
public interface IGameHubQuery
{
    /// <summary>Returns the hub of the game with this slug, or <c>null</c> when there is no such game.</summary>
    Task<GameHubReadModel?> GetAsync(string gameSlug, CancellationToken cancellationToken);
}
