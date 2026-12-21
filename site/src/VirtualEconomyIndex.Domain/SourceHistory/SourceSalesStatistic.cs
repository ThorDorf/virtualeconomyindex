namespace VirtualEconomyIndex.Domain.SourceHistory;

/// <summary>
/// The sales statistics a source reports for a variant over a window of days, table <c>source_sales_statistics</c>
/// (task DAT-088). Composite primary key.
/// </summary>
public class SourceSalesStatistic
{
    public int VariantIdentifier { get; set; }

    public string SourceName { get; set; } = string.Empty;

    public short WindowDays { get; set; }

    public decimal? MinimumPrice { get; set; }

    public decimal? MaximumPrice { get; set; }

    public decimal? AveragePrice { get; set; }

    public decimal? MedianPrice { get; set; }

    public int Volume { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public DateTime ObservedAtUtc { get; set; }
}
