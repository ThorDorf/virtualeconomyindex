namespace VirtualEconomyIndex.Domain.SourceHistory;

/// <summary>
/// One imported price of a variant on a day from one source, table <c>source_price_daily</c> (task DAT-088).
/// Composite primary key; imported history never mixes with our own observations (decision DATA-10).
/// </summary>
public class SourcePriceDaily
{
    public int VariantIdentifier { get; set; }

    public string SourceName { get; set; } = string.Empty;

    public DateOnly PriceDate { get; set; }

    public SourcePriceKind PriceKind { get; set; }

    public decimal PriceAmount { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public int? Volume { get; set; }

    public DateTime ImportedAtUtc { get; set; }
}
