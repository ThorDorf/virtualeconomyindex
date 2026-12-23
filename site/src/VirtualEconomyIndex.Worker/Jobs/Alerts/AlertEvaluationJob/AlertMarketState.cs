namespace VirtualEconomyIndex.Worker.Jobs.Alerts.AlertEvaluationJob;

/// <summary>What the market says now about the version an alert watches. A null value means that nothing current is known.</summary>
internal sealed record AlertMarketState(
    string ItemName,
    string ItemPath,
    string CurrencyCode,
    decimal? ReferencePrice,
    DateTime? ReferencePriceAtUtc,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    IReadOnlyList<AlertAsk> Asks,
    string? PictureAddress = null)
{
    /// <summary>The lowest current listing, on one marketplace when given.</summary>
    public AlertAsk? LowestAsk(short? marketplaceIdentifier) => Asks
        .Where(ask => marketplaceIdentifier is null || ask.MarketplaceIdentifier == marketplaceIdentifier)
        .MinBy(ask => ask.Price);
}
