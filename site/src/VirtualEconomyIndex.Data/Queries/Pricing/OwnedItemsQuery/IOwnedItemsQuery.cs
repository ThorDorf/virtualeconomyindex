#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Finds the items behind the names of an inventory, with today's price and the price at the start of a period.</summary>
public interface IOwnedItemsQuery
{
    /// <summary>The known items with a price, by market name; a name without one is left out. Nothing is cached: every inventory is different.</summary>
    /// <param name="gameSlug">The game of the inventory.</param>
    /// <param name="marketHashNames">The market names of the items.</param>
    /// <param name="startFrom">The first of the days whose closes make up the price at the start.</param>
    /// <param name="startUntil">The last of those days.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    Task<IReadOnlyDictionary<string, OwnedItemReadModel>> GetAsync(
        string gameSlug,
        IReadOnlyCollection<string> marketHashNames,
        DateOnly startFrom,
        DateOnly startUntil,
        CancellationToken cancellationToken);

    /// <summary>The names and pictures of a few variants, by identifier; an unknown one is left out.</summary>
    Task<IReadOnlyDictionary<int, OwnedItemPictureReadModel>> GetPicturesAsync(IReadOnlyCollection<int> variantIdentifiers, CancellationToken cancellationToken);
}
