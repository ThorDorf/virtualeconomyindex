namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>One item that costs less on one marketplace than on another, as it is printed.</summary>
/// <param name="VariantIdentifier">The variant whose prices are compared.</param>
/// <param name="Name">Its name, in words.</param>
/// <param name="Detail">Its condition, or null.</param>
/// <param name="Path">Its page.</param>
/// <param name="ImageKey">Its picture.</param>
/// <param name="ItemSlug">Its slug, for the link to the marketplace.</param>
/// <param name="VariantSlug">The slug of its condition, for the same link.</param>
/// <param name="LowMarketplaceSlug">Where it costs least.</param>
/// <param name="LowMarketplace">The name of that marketplace.</param>
/// <param name="LowPrice">The price there.</param>
/// <param name="HighMarketplace">Where it costs more.</param>
/// <param name="HighPrice">The price there; what the seller keeps when <paramref name="IsTrade"/>.</param>
/// <param name="Gap">The difference.</param>
/// <param name="IsTrade">Whether the difference is what is left after the fee of the seller.</param>
public sealed record MarketGap(
    int VariantIdentifier,
    string Name,
    string? Detail,
    string Path,
    string? ImageKey,
    string ItemSlug,
    string VariantSlug,
    string LowMarketplaceSlug,
    string LowMarketplace,
    string LowPrice,
    string HighMarketplace,
    string HighPrice,
    string Gap,
    bool IsTrade)
{
    /// <summary>The lowest price as a number, to choose by.</summary>
    public required decimal LowAmount { get; init; }
}
