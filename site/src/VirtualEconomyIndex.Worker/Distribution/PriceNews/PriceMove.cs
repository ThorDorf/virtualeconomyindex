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
    // One of our drawings, a real picture that is never shown here, or nothing.
    string? ImageSourceUrl = null);
