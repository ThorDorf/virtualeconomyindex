#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Finds an item that another one is compared with (task WEB-075).</summary>
public interface IComparisonItemQuery
{
    /// <summary>
    /// Returns the item, or null when the game has no item with this slug or the item has no current price: its daily closes
    /// repeat the last known price for ever, so they say nothing about today.
    /// </summary>
    Task<ComparisonItemReadModel?> GetAsync(short gameIdentifier, string itemSlug, CancellationToken cancellationToken);

    /// <summary>
    /// Returns those of the items that have a current price and a daily close of <paramref name="oldestDay"/> or before, so that a
    /// line from that day can be drawn, in the order of the slugs.
    /// </summary>
    Task<IReadOnlyList<ComparisonItemReadModel>> GetWithHistoryAsync(short gameIdentifier, IReadOnlyList<string> itemSlugs, DateOnly oldestDay, CancellationToken cancellationToken);
}
