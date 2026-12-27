#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>An item somebody owns.</summary>
/// <param name="VariantIdentifier">The variant.</param>
/// <param name="ItemName">The name of the item without its variant.</param>
/// <param name="VariantLabel">The label of the variant, such as "Field-Tested".</param>
/// <param name="CategoryPath">The path of its category, or null.</param>
/// <param name="ImageSourceUrl">The key of its picture, or null.</param>
/// <param name="PagePath">The address of its page, or null when it has none.</param>
/// <param name="VariantPath">The address of this variant, or that of the item for its default variant; null when it has none.</param>
/// <param name="Price">Today's reference price.</param>
/// <param name="CheapestPrice">The cheapest offer behind that price: what a buyer has to pay today.</param>
/// <param name="StartPrice">The middle one of the closes at the start of the period, so that one odd day does not count; null without a close.</param>
/// <param name="Offers">The cheapest offer of each marketplace that is shown and up to date.</param>
public sealed record OwnedItemReadModel(
    int VariantIdentifier,
    string ItemName,
    string VariantLabel,
    string? CategoryPath,
    string? ImageSourceUrl,
    string? PagePath,
    string? VariantPath,
    decimal Price,
    decimal CheapestPrice,
    decimal? StartPrice,
    IReadOnlyList<OwnedItemOffer> Offers);

/// <summary>The cheapest offer of one marketplace.</summary>
/// <param name="ConnectorName">The name of the marketplace in the configuration.</param>
/// <param name="MarketplaceName">Its name for people.</param>
/// <param name="Price">What a buyer pays there.</param>
public sealed record OwnedItemOffer(string ConnectorName, string MarketplaceName, decimal Price);

/// <summary>What a picture needs of an item.</summary>
/// <param name="ItemName">The name of the item without its variant.</param>
/// <param name="VariantLabel">The label of the variant.</param>
/// <param name="CategoryPath">The path of its category, or null.</param>
/// <param name="ImageSourceUrl">The key of its picture, or null.</param>
public sealed record OwnedItemPictureReadModel(string ItemName, string VariantLabel, string? CategoryPath, string? ImageSourceUrl);
