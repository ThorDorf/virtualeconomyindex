#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The items of one game that the "Higher or lower" game can ask about, with their closing price of one day.</summary>
public interface IHigherOrLowerItemsQuery
{
    /// <summary>
    /// Reads the newest day of the requested range that has closing prices of our own archive, and the items of that day
    /// that meet the limits, highest listed or traded value first. Null when the game is unknown or no day in the range has prices.
    /// </summary>
    Task<HigherOrLowerItemsReadModel?> GetAsync(HigherOrLowerItemsRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the items of the first hour of <see cref="HigherOrLowerItemsRequest.NewestPriceDate"/> in which at least
    /// <paramref name="minimumItemCount"/> items meet the limits, with their prices of that hour. Only hours before
    /// <paramref name="beforeHourUtc"/> count, because the prices of a finished hour do not change. Null when there is none.
    /// </summary>
    Task<HigherOrLowerItemsReadModel?> GetOfFirstHourAsync(
        HigherOrLowerItemsRequest request,
        DateTime beforeHourUtc,
        int minimumItemCount,
        CancellationToken cancellationToken);
}
