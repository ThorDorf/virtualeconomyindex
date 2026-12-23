namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Everything the trade-up calculator needs from the catalogue for one contract (task DAT-091).</summary>
public interface ITradeUpContractQuery
{
    /// <summary>The most references one request may carry: the ten inputs of a contract.</summary>
    const int MaximumReferences = 10;

    /// <summary>
    /// Finds the variants behind <paramref name="variantReferences"/>, each written as <c>{itemSlug}.{variantSlug}</c> or as
    /// the market hash name, with or without the exterior at its end, and every item one rarity above them in the same collections.
    /// Returns <c>null</c> for an unknown game.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">There are more than <see cref="MaximumReferences"/> references.</exception>
    Task<TradeUpContractReadModel?> GetAsync(string gameSlug, IReadOnlyCollection<string> variantReferences, CancellationToken cancellationToken);
}
