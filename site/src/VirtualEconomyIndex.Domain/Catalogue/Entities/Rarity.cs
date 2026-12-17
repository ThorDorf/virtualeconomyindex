namespace VirtualEconomyIndex.Domain.Catalogue;

public class Rarity
{
    public short Identifier { get; set; }

    public short GameIdentifier { get; set; }

    public string RarityKey { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string ColourHex { get; set; } = string.Empty;

    public short SortOrder { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
