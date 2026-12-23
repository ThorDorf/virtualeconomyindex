#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The price moves of the last 7 days that are worth telling somebody about.</summary>
public interface IWeeklyMovesQuery
{
    /// <summary>
    /// The items of every released game in the 7 day lists of <c>movers_snapshots</c> that have a page and a real picture, one row
    /// per item, in no useful order. A list calculated before <paramref name="calculatedSinceUtc"/> is left out.
    /// </summary>
    Task<IReadOnlyList<WeeklyMoveReadModel>> GetAsync(DateTime calculatedSinceUtc, CancellationToken cancellationToken);
}
