#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of an item of Old School RuneScape or RuneScape 3. Every amount is in coins.</summary>
/// <param name="ItemIdentifier">The item identifier of the game.</param>
/// <param name="IsMembersOnly">True when only members can use the item.</param>
/// <param name="BuyLimit">How many a player can buy on the Grand Exchange in four hours, or null when unknown.</param>
/// <param name="LowAlchemyValue">The coins that Low Level Alchemy gives, or null.</param>
/// <param name="HighAlchemyValue">The coins that High Level Alchemy gives, or null.</param>
/// <param name="StoreValue">The item's value in the game's own stores, or null.</param>
public sealed record RuneScapeItem(
    int ItemIdentifier,
    bool IsMembersOnly,
    int? BuyLimit,
    int? LowAlchemyValue,
    int? HighAlchemyValue,
    int? StoreValue) : IItemAttributes;
