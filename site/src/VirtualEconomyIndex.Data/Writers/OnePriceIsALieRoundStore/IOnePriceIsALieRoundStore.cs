#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>The rounds of the game "One price is a lie" and the votes of its visitors.</summary>
public interface IOnePriceIsALieRoundStore
{
    /// <summary>The identifiers of the newest rounds, newest first.</summary>
    Task<IReadOnlyList<int>> GetNewestIdentifiersAsync(int count, CancellationToken cancellationToken);

    /// <summary>The questions of a round in their order, each with its items in theirs; empty when there is no such round.</summary>
    Task<IReadOnlyList<IReadOnlyList<OnePriceIsALieChoice>>> GetAsync(int roundIdentifier, CancellationToken cancellationToken);

    /// <summary>Stores new rounds, all or none. False when another request has just stored rounds of that day.</summary>
    Task<bool> TryAddAsync(IReadOnlyCollection<OnePriceIsALieItem> items, CancellationToken cancellationToken);

    /// <summary>Adds one vote. Does nothing when there is no such item.</summary>
    Task AddVoteAsync(int roundIdentifier, int position, int slot, CancellationToken cancellationToken);
}
