namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// The daily exchange rate of a currency against the United States dollar, table <c>exchange_rates</c>
/// (data model section 2.2). Primary key: currency and rate date.
/// </summary>
public class ExchangeRate
{
    public short CurrencyIdentifier { get; set; }

    public DateOnly RateDate { get; set; }

    public decimal UnitsPerUnitedStatesDollar { get; set; }

    public string SourceName { get; set; } = string.Empty;

    public DateTime ImportedAtUtc { get; set; }

    public Currency? Currency { get; set; }
}
