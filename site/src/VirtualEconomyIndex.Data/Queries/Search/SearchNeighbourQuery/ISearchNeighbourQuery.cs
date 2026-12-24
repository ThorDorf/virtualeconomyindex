#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>The items that belong to a result: more of the same kind, or what a price list or a game holds.</summary>
public interface ISearchNeighbourQuery
{
    /// <summary>
    /// The best known items with a picture and a price: in the category of <paramref name="result"/> and without it when that is an
    /// item or a container, otherwise in the price list or the game. Empty for another result.
    /// </summary>
    Task<SearchNeighboursReadModel> GetAsync(SearchResultReadModel result, int limit, CancellationToken cancellationToken);
}
