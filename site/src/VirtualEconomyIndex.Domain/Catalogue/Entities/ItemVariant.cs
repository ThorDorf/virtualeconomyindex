namespace VirtualEconomyIndex.Domain.Catalogue;

public class ItemVariant
{
    public int Identifier { get; set; }

    public int ItemIdentifier { get; set; }

    public short GameIdentifier { get; set; }

    public string? MarketHashName { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public short SortOrder { get; set; }

    public long? EstimatedSupply { get; set; }

    public string? SupplySource { get; set; }

    public ItemStatus Status { get; set; }

    public string? AttributesJson { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public Item? Item { get; set; }
}
