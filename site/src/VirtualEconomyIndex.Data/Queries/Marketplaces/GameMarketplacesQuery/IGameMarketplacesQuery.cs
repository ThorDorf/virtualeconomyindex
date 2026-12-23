#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>Reads where the items of every released game are traded.</summary>
public interface IGameMarketplacesQuery
{
    /// <summary>One entry per released game with a price that has not expired, in the order of the game list.</summary>
    Task<IReadOnlyList<GameMarketplacesReadModel>> GetAsync(CancellationToken cancellationToken);
}
