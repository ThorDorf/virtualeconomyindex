namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Reads the price moves that are worth a post.</summary>
public interface IPriceMoveReader
{
    /// <summary>The moves of every released game in the order of the game list, rises first and the largest move first; an item is there once.</summary>
    Task<IReadOnlyList<PriceMove>> ReadAsync(DateTime calculatedSinceUtc, CancellationToken cancellationToken);
}
