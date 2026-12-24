#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>The complete sets of the card games.</summary>
public interface ITradingCardSetStore
{
    /// <summary>The complete sets of a game, the newest first.</summary>
    Task<IReadOnlyList<TradingCardSetReadModel>> GetAllAsync(string gameSlug, CancellationToken cancellationToken);

    /// <summary>Stores sets by the name of their category; one without a category is left out. Returns how many were stored.</summary>
    Task<int> SaveAsync(string gameSlug, IReadOnlyDictionary<string, TradingCardSet> setsByName, CancellationToken cancellationToken);
}

/// <summary>A complete set as its page shows it.</summary>
/// <param name="Name">The name of the set.</param>
/// <param name="Path">The path of its category, without the game.</param>
/// <param name="Cards">Every card, by number.</param>
/// <param name="Facts">The stored row.</param>
public sealed record TradingCardSetReadModel(string Name, string Path, IReadOnlyList<TradingCardSetCard> Cards, TradingCardSet Facts);
