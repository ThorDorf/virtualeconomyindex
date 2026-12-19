namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A <c>container_valuation_daily</c> row; the date is read as numbers because the provider cannot read a <c>DATE</c> into <see cref="DateOnly"/> in a projection.</summary>
internal sealed class ContainerPageValuationPointRow
{
    public int Year { get; init; }

    public int Month { get; init; }

    public int Day { get; init; }

    public decimal ExpectedValue { get; init; }

    public decimal OpeningCost { get; init; }
}
