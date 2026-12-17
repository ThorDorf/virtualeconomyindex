namespace VirtualEconomyIndex.Domain.Catalogue;

public class ContainerContent
{
    public int ContainerIdentifier { get; set; }

    public int ItemIdentifier { get; set; }

    public short? RarityIdentifier { get; set; }

    public bool IsSpecialItem { get; set; }

    public decimal? DropProbability { get; set; }

    public Item? Item { get; set; }
}
