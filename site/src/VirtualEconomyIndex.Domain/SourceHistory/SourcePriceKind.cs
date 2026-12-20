namespace VirtualEconomyIndex.Domain.SourceHistory;

/// <summary>The kind of price a source reports for a day, column <c>source_price_daily.price_kind</c>, stored by name.</summary>
public enum SourcePriceKind
{
    MedianSale,
    AverageSale,
    LowestAsk,
}
