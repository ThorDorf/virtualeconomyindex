namespace VirtualEconomyIndex.Domain.Site;

public sealed class CacheInvalidationEvent
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string Tag { get; set; } = string.Empty;
    public bool PurgesEdge { get; set; }
    public DateTime? EdgePurgedAtUtc { get; set; }
}
