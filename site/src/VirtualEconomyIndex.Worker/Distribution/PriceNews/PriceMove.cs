using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>One item whose price moved in the last 24 hours.</summary>
public sealed record PriceMove(
    string GameSlug,
    string GameName,
    // Dollars or the money of the game.
    string CurrencyCode,
    MoversDirection Direction,
    int VariantIdentifier,
    // With its version, such as the condition.
    string ItemName,
    string PagePath,
    decimal Price,
    decimal ChangePercent)
{
    public bool Rises => Direction == MoversDirection.Gainers;
}
