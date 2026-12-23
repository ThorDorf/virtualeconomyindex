#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Reads a list of items with their price, its change over a month and over the change window, and what is traded per day.</summary>
public interface IItemPriceListQuery
{
    /// <summary>
    /// Returns the list ordered by value traded per day, or <c>null</c> when the game does not exist. Items that are not in the
    /// catalogue or have no recent price are left out.
    /// </summary>
    Task<ItemPriceListReadModel?> GetAsync(ItemPriceListRequest request, CancellationToken cancellationToken);
}
