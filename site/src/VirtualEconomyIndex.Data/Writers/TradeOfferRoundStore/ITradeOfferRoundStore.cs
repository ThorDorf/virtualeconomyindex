#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>The rounds of the game "Trade offer" and the votes of its visitors.</summary>
public interface ITradeOfferRoundStore
{
    /// <summary>The identifiers of the newest rounds, newest first.</summary>
    Task<IReadOnlyList<int>> GetNewestIdentifiersAsync(int count, CancellationToken cancellationToken);

    /// <summary>The offers of a round in their order; empty when there is no such round.</summary>
    Task<IReadOnlyList<TradeOfferQuestion>> GetAsync(int roundIdentifier, CancellationToken cancellationToken);

    /// <summary>Stores new rounds, all or none. False when another request has just stored rounds of that day.</summary>
    Task<bool> TryAddAsync(IReadOnlyCollection<TradeOfferItem> items, CancellationToken cancellationToken);

    /// <summary>Adds one vote. Does nothing when there is no such offer.</summary>
    Task AddVoteAsync(int roundIdentifier, int position, bool isAccepted, CancellationToken cancellationToken);
}
