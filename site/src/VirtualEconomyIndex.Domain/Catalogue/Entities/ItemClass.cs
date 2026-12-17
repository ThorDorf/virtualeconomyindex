namespace VirtualEconomyIndex.Domain.Catalogue;

public class ItemClass
{
    public short Identifier { get; set; }

    public short GameIdentifier { get; set; }

    public string ClassKey { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string PluralName { get; set; } = string.Empty;

    public ItemClassTemplate TemplateName { get; set; }

    public short SortOrder { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
