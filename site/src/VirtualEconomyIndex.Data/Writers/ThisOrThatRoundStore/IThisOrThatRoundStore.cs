#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>The rounds of the game "This or that" and the votes of its visitors.</summary>
public interface IThisOrThatRoundStore
{
    /// <summary>The identifiers of the newest rounds, newest first.</summary>
    Task<IReadOnlyList<int>> GetNewestIdentifiersAsync(int count, CancellationToken cancellationToken);

    /// <summary>The questions of a round in their order; empty when there is no such round.</summary>
    Task<IReadOnlyList<ThisOrThatQuestion>> GetAsync(int roundIdentifier, CancellationToken cancellationToken);

    /// <summary>Stores new rounds, all or none. False when another request has just stored rounds of that day.</summary>
    Task<bool> TryAddAsync(IReadOnlyCollection<ThisOrThatPair> pairs, CancellationToken cancellationToken);

    /// <summary>Adds one vote. Does nothing when there is no such question.</summary>
    Task AddVoteAsync(int roundIdentifier, int position, bool isForFirst, CancellationToken cancellationToken);
}
