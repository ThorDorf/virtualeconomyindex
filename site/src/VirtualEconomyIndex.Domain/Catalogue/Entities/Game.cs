namespace VirtualEconomyIndex.Domain.Catalogue;

public class Game
{
    public short Identifier { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string ShortName { get; set; } = string.Empty;

    public string? SourceGameKey { get; set; }

    public EconomyType EconomyType { get; set; }

    public short? NativeCurrencyIdentifier { get; set; }

    public bool IsReleased { get; set; }

    public short SortOrder { get; set; }

    public string? AttributesJson { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
