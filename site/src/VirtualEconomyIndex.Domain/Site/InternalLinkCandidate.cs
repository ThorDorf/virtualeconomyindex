namespace VirtualEconomyIndex.Domain.Site;

public sealed class InternalLinkCandidate
{
    public long JobRunIdentifier { get; set; }
    public int SourcePageIdentifier { get; set; }
    public string TargetUrlPath { get; set; } = string.Empty;
    public int? TargetPageIdentifier { get; set; }
    public InternalLinkTargetStatus TargetStatus { get; set; }
    public short LinkCount { get; set; }
}
