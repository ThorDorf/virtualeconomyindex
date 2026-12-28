#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Finds the items behind the names of many inventories at once, with today's price and its change.</summary>
public interface IInventoryPricesQuery
{
    /// <summary>The known items with a price, by market name; a name without one is left out.</summary>
    Task<IReadOnlyDictionary<string, InventoryPriceReadModel>> GetAsync(string gameSlug, IReadOnlyCollection<string> marketHashNames, CancellationToken cancellationToken);
}

/// <summary>An item with its price now.</summary>
/// <param name="VariantIdentifier">The variant.</param>
/// <param name="ItemName">The name of the item without its variant.</param>
/// <param name="VariantLabel">The label of the variant, such as "Field-Tested".</param>
/// <param name="CategoryPath">The path of its category, or null.</param>
/// <param name="ImageSourceUrl">The key of its picture, or null.</param>
/// <param name="PagePath">The address of the page of this variant, or null when it has none.</param>
/// <param name="Price">The price that the page of the item shows.</param>
/// <param name="ChangePercent24Hours">Its change over 24 hours, or null while it is not known.</param>
public sealed record InventoryPriceReadModel(
    int VariantIdentifier,
    string ItemName,
    string VariantLabel,
    string? CategoryPath,
    string? ImageSourceUrl,
    string? PagePath,
    decimal Price,
    decimal? ChangePercent24Hours);
