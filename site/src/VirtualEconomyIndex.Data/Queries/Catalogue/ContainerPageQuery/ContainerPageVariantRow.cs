namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A variant of a content item joined to its reference price.</summary>
internal sealed class ContainerPageVariantRow
{
    public int ItemIdentifier { get; init; }

    public int Identifier { get; init; }

    public string Label { get; init; } = string.Empty;

    public string? AttributesJson { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? CalculatedAtUtc { get; init; }
}
