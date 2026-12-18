namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the released games for navigation, the home page and the <c>{gameSlug:game}</c> route constraint (data model section 7, row <c>GameList</c>).</summary>
public interface IGameListQuery
{
    /// <summary>Returns the released games in display order. The result is never <c>null</c>; it is empty when no game is released.</summary>
    Task<GameListReadModel> GetAsync(CancellationToken cancellationToken);
}
