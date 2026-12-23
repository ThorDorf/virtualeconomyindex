namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The one item that stands for each game.</summary>
public interface IGameShowpieceQuery
{
    /// <summary>One entry per released game that has a priced item, in the order of the game list.</summary>
    Task<IReadOnlyList<GameShowpieceReadModel>> GetAsync(CancellationToken cancellationToken);
}
