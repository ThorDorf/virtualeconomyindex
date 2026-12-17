namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>A fiat or game currency, table <c>currencies</c> (data model section 2.2).</summary>
public class Currency
{
    public short Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Symbol { get; set; } = string.Empty;

    public CurrencyType CurrencyType { get; set; }

    public byte DecimalPlaces { get; set; }

    public short? GameIdentifier { get; set; }

    public bool IsSelectable { get; set; }

    public short SortOrder { get; set; }
}
