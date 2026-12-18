namespace VirtualEconomyIndex.Data.Queries.Home;

/// <summary>The data of the home page. <see cref="ItemCount"/> is the sum over the released games.</summary>
public sealed record HomePageReadModel(
    IReadOnlyList<HomePageGameReadModel> Games,
    IReadOnlyList<HomePageIndexReadModel> Indexes,
    IReadOnlyList<HomePageMoverReadModel> Gainers,
    IReadOnlyList<HomePageMoverReadModel> Losers,
    IReadOnlyList<HomePageTopItemReadModel> TopItems,
    IReadOnlyList<HomePageArticleReadModel> LatestContent,
    int ItemCount,
    int MarketplaceCount);
