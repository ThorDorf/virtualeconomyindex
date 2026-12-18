namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The data of a game hub page. <see cref="CapitalisationSeries"/> is in ascending date order.</summary>
public sealed record GameHubReadModel(
    GameHubGameReadModel Game,
    IReadOnlyList<GameHubCategoryReadModel> Categories,
    IReadOnlyList<GameHubIndexReadModel> Indexes,
    IReadOnlyList<GameHubCapitalisationPointReadModel> CapitalisationSeries,
    IReadOnlyList<GameHubMoverReadModel> Gainers,
    IReadOnlyList<GameHubMoverReadModel> Losers,
    IReadOnlyList<GameHubItemReadModel> NewestItems,
    IReadOnlyList<GameHubContainerReadModel> NewestContainers);
