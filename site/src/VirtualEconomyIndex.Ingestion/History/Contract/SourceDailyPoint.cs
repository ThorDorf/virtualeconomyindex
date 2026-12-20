namespace VirtualEconomyIndex.Ingestion.History.Contract;

/// <summary>One day of a published series. <paramref name="PriceKind"/> names what the price is (for example a median sale).</summary>
public sealed record SourceDailyPoint(DateOnly Date, string PriceKind, decimal Price, string CurrencyCode, int? Volume);
