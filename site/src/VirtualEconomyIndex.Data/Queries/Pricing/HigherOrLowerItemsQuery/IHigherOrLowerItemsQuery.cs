#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The items of one game that the "Higher or lower" game can ask about, with their closing price of one day.</summary>
public interface IHigherOrLowerItemsQuery
{
    /// <summary>
    /// Reads the newest day of the requested range that has closing prices of our own archive, and the items of that day
    /// that meet the limits, highest listed value first. Null when the game is unknown or no day in the range has prices.
    /// </summary>
    Task<HigherOrLowerItemsReadModel?> GetAsync(HigherOrLowerItemsRequest request, CancellationToken cancellationToken);
}
