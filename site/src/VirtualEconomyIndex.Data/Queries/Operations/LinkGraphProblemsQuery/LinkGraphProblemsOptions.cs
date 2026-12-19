#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Operations;

/// <summary>The two <c>LinkGraph</c> thresholds of the orphan report (architecture section 8).</summary>
public sealed class LinkGraphProblemsOptions
{
    public const string SectionName = "LinkGraph";

    public int MinimumInboundLinks { get; set; }

    public int MaximumClickDepth { get; set; }
}
