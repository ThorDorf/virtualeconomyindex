using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Operations;

/// <summary>
/// One problem. For a page problem (<see cref="LinkGraphProblemType.BelowMinimumInboundLinks"/>,
/// <see cref="LinkGraphProblemType.BeyondMaximumClickDepth"/>) <see cref="UrlPath"/> is the page and
/// <see cref="PageType"/>, <see cref="InboundLinkCount"/> and <see cref="ClickDepth"/> are set (the click depth is
/// <c>null</c> when the page is unreachable); the link fields are <c>null</c>. For a link problem
/// <see cref="UrlPath"/> is the source page and <see cref="TargetUrlPath"/>, <see cref="TargetStatus"/> and
/// <see cref="LinkCount"/> are set; the page fields are <c>null</c>.
/// </summary>
public sealed record LinkGraphProblemEntryReadModel(
    string UrlPath,
    PageType? PageType,
    int? InboundLinkCount,
    byte? ClickDepth,
    string? TargetUrlPath,
    InternalLinkTargetStatus? TargetStatus,
    int? LinkCount);
