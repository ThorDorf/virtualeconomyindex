namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Reads the items that an idea speaks of.</summary>
public interface IPricedItemReader
{
    /// <summary>Null when the item has no page, no fresh price or too few offers.</summary>
    Task<PricedItem?> ReadAsync(PriceIdeaItemOptions item, int minimumOffers, DateTime calculatedSinceUtc, CancellationToken cancellationToken);
}

/// <summary>An item with its price now.</summary>
public sealed record PricedItem(string Name, string PagePath, int VariantIdentifier, decimal Price, string CurrencyCode, string? ImageSourceUrl);
