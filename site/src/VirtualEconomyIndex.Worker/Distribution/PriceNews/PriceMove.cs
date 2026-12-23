namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>An item with its price now and the change since yesterday.</summary>
public sealed record PriceMove(
    string GameSlug,
    // Dollars or the money of the game.
    string CurrencyCode,
    int VariantIdentifier,
    // With its version, such as the condition.
    string ItemName,
    string PagePath,
    decimal Price,
    decimal ChangePercent,
    // A picture of the item, one of our drawings, or nothing.
    string? ImageSourceUrl = null);
