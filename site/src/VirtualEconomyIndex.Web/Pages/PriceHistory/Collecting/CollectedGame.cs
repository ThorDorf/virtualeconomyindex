namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Collecting;

/// <summary>Everything kept for one game, by item name.</summary>
public sealed record CollectedGame(DateTime LatestAtUtc, IReadOnlyDictionary<string, CollectedPrices> Items)
{
    public static CollectedGame Empty { get; } = new(DateTime.MinValue, new Dictionary<string, CollectedPrices>());
}
