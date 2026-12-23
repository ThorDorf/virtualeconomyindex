#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The largest moves of the last 24 hours in every released game, or of 7 days in a game without a move in 24 hours.</summary>
public interface IMoversOverviewQuery
{
    /// <summary>
    /// Reads at most <paramref name="itemsPerDirection"/> risers and fallers of every released game that has any, in the order of
    /// the game list. An item is there once per direction, with its largest move, and only when it has a page. For the wall of
    /// tiles it also picks at most <paramref name="wallItemCount"/> of these items: the largest rises and
    /// falls in turn, ordered by the money in them.
    /// </summary>
    Task<MoversOverviewReadModel> GetAsync(int itemsPerDirection, int wallItemCount, CancellationToken cancellationToken);
}
