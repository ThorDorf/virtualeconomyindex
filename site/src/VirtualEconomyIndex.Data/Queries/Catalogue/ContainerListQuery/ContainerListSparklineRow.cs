namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A daily close; the date is read as numbers because the provider cannot read a <c>DATE</c> into <see cref="DateOnly"/> in a projection.</summary>
internal sealed class ContainerListSparklineRow
{
    public int VariantIdentifier { get; init; }

    public int Year { get; init; }

    public int Month { get; init; }

    public int Day { get; init; }

    public decimal ClosePrice { get; init; }
}
