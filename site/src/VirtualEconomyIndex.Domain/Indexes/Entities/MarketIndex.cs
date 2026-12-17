namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// A named, documented index (table <c>indexes</c>). The class is not named <c>Index</c> because <c>System.Index</c> exists.
/// </summary>
public sealed class MarketIndex
{
    public short Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string ConfigurationKey { get; set; } = string.Empty;

    public short? GameIdentifier { get; set; }

    public decimal BaseValue { get; set; }

    public DateOnly BaseDate { get; set; }

    public decimal Divisor { get; set; }

    public decimal? CurrentValue { get; set; }

    public decimal? PreviousCloseValue { get; set; }

    public DateTime? CurrentValueAtUtc { get; set; }

    public IndexStatus Status { get; set; }

    public List<IndexConstituent> Constituents { get; set; } = [];
}
