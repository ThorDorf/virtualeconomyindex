using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One page of the case list with price, expected value and return (data model section 7, row <c>ContainerList</c>; product specification section 3.6).</summary>
public interface IContainerListQuery
{
    /// <summary>
    /// Returns one page of the containers of a game. Returns <c>null</c> when the game does not exist; a game without
    /// containers returns an empty list with a total count of 0.
    /// </summary>
    Task<ContainerListReadModel?> GetAsync(
        string gameSlug,
        ContainerListSort sort,
        PagedRequest page,
        CancellationToken cancellationToken) => GetAsync(gameSlug, containerType: null, sort, page, cancellationToken);

    /// <summary>The same for the containers of one type, or of every type when <paramref name="containerType"/> is <c>null</c>.</summary>
    Task<ContainerListReadModel?> GetAsync(
        string gameSlug,
        ContainerType? containerType,
        ContainerListSort sort,
        PagedRequest page,
        CancellationToken cancellationToken);
}
