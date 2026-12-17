namespace VirtualEconomyIndex.Domain.Catalogue;

public class Container
{
    public int Identifier { get; set; }

    public int ItemIdentifier { get; set; }

    public ContainerType ContainerType { get; set; }

    public int? KeyItemIdentifier { get; set; }

    public string? AttributesJson { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public Item? Item { get; set; }

    public List<ContainerContent> Contents { get; set; } = [];
}
