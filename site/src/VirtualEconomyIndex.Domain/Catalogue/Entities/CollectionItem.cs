namespace VirtualEconomyIndex.Domain.Catalogue;

public class CollectionItem
{
    public int CollectionIdentifier { get; set; }

    public int ItemIdentifier { get; set; }

    public Item? Item { get; set; }
}
