namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>What the page with every item of a game can be narrowed down to. Each count leaves its own kind of choice out, so it says what a visitor gets by changing that one.</summary>
/// <param name="Categories">The kinds of the game with their items, the largest kind of the game first, also when it holds no items of what is chosen.</param>
/// <param name="CategoryTotal">The items of all kinds.</param>
/// <param name="PriceSteps">The items by <see cref="AllItemsPrice.MagnitudeOf"/> of their price, the dearest first; null stands for items without a price.</param>
/// <param name="AllPriceSteps">The same for every item of the game, whatever is chosen, so that the choices stay the same.</param>
/// <param name="WeekTotal">The items whatever their price did.</param>
/// <param name="UpCount">The items whose price went up this week.</param>
/// <param name="DownCount">The items whose price went down this week.</param>
public sealed record AllItemsChoicesReadModel(
    IReadOnlyList<AllItemsCategoryReadModel> Categories,
    int CategoryTotal,
    IReadOnlyList<AllItemsPriceStepReadModel> PriceSteps,
    IReadOnlyList<AllItemsPriceStepReadModel> AllPriceSteps,
    int WeekTotal,
    int UpCount,
    int DownCount);
