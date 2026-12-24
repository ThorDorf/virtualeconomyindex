#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>Every card of the sets of the card games.</summary>
public interface ITradingCardSetStore
{
    /// <summary>The set of a category, or null when its cards are not stored.</summary>
    Task<TradingCardSetReadModel?> GetAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken);

    /// <summary>The day a set came out, or null when it is not stored.</summary>
    Task<DateOnly?> GetReleasedOnAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken);

    /// <summary>The sets of a game without their cards, the newest first.</summary>
    Task<IReadOnlyList<TradingCardSetSummary>> GetSummariesAsync(string gameSlug, CancellationToken cancellationToken);

    /// <summary>Stores sets by the name of their category. One without a category, or stored from the same reading of the source, is left out.</summary>
    Task SaveAsync(string gameSlug, IReadOnlyDictionary<string, TradingCardSet> setsByName, CancellationToken cancellationToken);
}

/// <summary>A set as its page shows it.</summary>
/// <param name="Name">The name of the set.</param>
/// <param name="Cards">Every card, by number.</param>
/// <param name="Facts">The stored row.</param>
public sealed record TradingCardSetReadModel(string Name, IReadOnlyList<TradingCardSetCard> Cards, TradingCardSet Facts);

/// <summary>A set as the pages of other sets show it.</summary>
/// <param name="Name">The name of the set.</param>
/// <param name="Path">The path of its category, without the game.</param>
/// <param name="CardCount">The number of its cards.</param>
/// <param name="TotalPrice">What they cost together, in United States dollars.</param>
/// <param name="TopProductIdentifier">The product identifier at TCGplayer of the most valuable card.</param>
public sealed record TradingCardSetSummary(string Name, string Path, int CardCount, decimal TotalPrice, int TopProductIdentifier);
