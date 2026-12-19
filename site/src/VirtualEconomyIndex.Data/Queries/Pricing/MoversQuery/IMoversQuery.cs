#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The ranked gainers or losers of a game for one window (data model section 7, row <c>Movers</c>).</summary>
public interface IMoversQuery
{
    /// <summary>
    /// The rows of the latest snapshot ordered by position; <c>null</c> when the game does not exist, an empty row list when
    /// the snapshot has no rows.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="windowKey"/> is not one of <see cref="MoversWindowKeys.All"/>, or <paramref name="direction"/> is not a defined value.</exception>
    Task<MoversReadModel?> GetAsync(string gameSlug, string windowKey, MoversDirection direction, CancellationToken cancellationToken);
}
