namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Which items had a post of their own lately.</summary>
public interface ISingleItemLog
{
    /// <summary>The page paths of these items.</summary>
    Task<IReadOnlySet<string>> GetPathsSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken);
}
