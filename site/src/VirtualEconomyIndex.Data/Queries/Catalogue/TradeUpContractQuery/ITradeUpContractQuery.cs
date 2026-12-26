namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Everything the trade-up calculator needs from the catalogue for one contract (task DAT-091).</summary>
public interface ITradeUpContractQuery
{
    /// <summary>The most references one request may carry: the ten inputs of a contract.</summary>
    const int MaximumReferences = 10;

    /// <summary>The rarity whose skins become a knife or gloves: five of them, from the case of their collection.</summary>
    const string CovertRarityName = "Covert";

    /// <summary>
    /// Finds the variants behind <paramref name="variantReferences"/>, each written as <c>{itemSlug}.{variantSlug}</c> or as
    /// the market hash name, with or without the exterior at its end, and every item one rarity above them in the same collections;
    /// above a Covert skin stand the knives and gloves of the case with that collection.
    /// Returns <c>null</c> for an unknown game.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">There are more than <see cref="MaximumReferences"/> references.</exception>
    Task<TradeUpContractReadModel?> GetAsync(string gameSlug, IReadOnlyCollection<string> variantReferences, CancellationToken cancellationToken);

    /// <summary>
    /// Every skin of a rarity that can go into a contract and has a price, of one kind, one input per exterior with
    /// <c>{itemSlug}.{variantSlug}</c> as its reference, and every item one rarity above in the same collections. Skins whose
    /// collection has nothing above them are left out. Empty for a rarity without skins, <c>null</c> for an unknown game.
    /// The answer is too large for the cache, so the caller keeps what it makes of it.
    /// </summary>
    Task<TradeUpContractReadModel?> GetByRarityAsync(string gameSlug, string rarityName, TradeUpInputKind kind, CancellationToken cancellationToken);
}
