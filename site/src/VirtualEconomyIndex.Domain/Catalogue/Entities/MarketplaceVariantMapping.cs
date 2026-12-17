namespace VirtualEconomyIndex.Domain.Catalogue;

public class MarketplaceVariantMapping
{
    public short MarketplaceIdentifier { get; set; }

    public string ExternalItemIdentifier { get; set; } = string.Empty;

    public int VariantIdentifier { get; set; }
}
