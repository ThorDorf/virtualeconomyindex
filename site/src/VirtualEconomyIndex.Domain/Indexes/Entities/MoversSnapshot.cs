namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// One ranked entry of the gainers or losers list for a game and window (table <c>movers_snapshots</c>).
/// </summary>
public sealed class MoversSnapshot
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public short GameIdentifier { get; set; }

    public string WindowKey { get; set; } = string.Empty;

    public MoversDirection Direction { get; set; }

    public short Position { get; set; }

    public int VariantIdentifier { get; set; }

    public decimal Price { get; set; }

    public decimal PreviousPrice { get; set; }

    public decimal ChangePercent { get; set; }

    public DateTime CalculatedAtUtc { get; set; }
}
