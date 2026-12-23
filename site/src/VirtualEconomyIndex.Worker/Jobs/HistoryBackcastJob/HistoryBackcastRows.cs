using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>One imported price of a variant on a day.</summary>
public sealed record BackcastSourcePoint(
    int VariantIdentifier,
    string SourceName,
    DateOnly PriceDate,
    SourcePriceKind PriceKind,
    decimal PriceAmount,
    string CurrencyCode,
    int? Volume);

/// <summary>One <c>reference_price_daily</c> row to write with <c>history_basis</c> <c>Backcast</c>.</summary>
public sealed record BackcastDay(int VariantIdentifier, DateOnly PriceDate, decimal Price, int TotalQuantity);

/// <summary>The first daily close of our own archive of a variant.</summary>
public sealed record FirstOwnClose(DateOnly Day, decimal Price);
