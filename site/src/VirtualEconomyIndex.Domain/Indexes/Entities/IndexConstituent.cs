namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// One variant that belongs to an index for a period (table <c>index_constituents</c>, composite primary key).
/// </summary>
public sealed class IndexConstituent
{
    public short IndexIdentifier { get; set; }

    public DateOnly EffectiveFromDate { get; set; }

    public int VariantIdentifier { get; set; }

    public DateOnly? EffectiveToDate { get; set; }

    public decimal Units { get; set; }

    public decimal Weight { get; set; }

    public short Position { get; set; }

    public MarketIndex? Index { get; set; }
}
