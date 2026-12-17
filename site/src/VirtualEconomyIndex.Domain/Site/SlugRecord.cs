namespace VirtualEconomyIndex.Domain.Site;

public sealed class SlugRecord
{
    public int Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string ScopeKey { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int EntityIdentifier { get; set; }
    public bool IsCurrent { get; set; }
}
