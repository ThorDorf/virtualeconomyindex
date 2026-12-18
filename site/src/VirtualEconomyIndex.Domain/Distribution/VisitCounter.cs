namespace VirtualEconomyIndex.Domain.Distribution;

/// <summary>One number per day and source, with no cookie, address or identifier (data model section 2.8).</summary>
public sealed class VisitCounter
{
    public DateOnly VisitDate { get; set; }
    public string SourceKey { get; set; } = string.Empty;
    public long VisitCount { get; set; }
}
