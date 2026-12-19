#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Operations;

/// <summary>The five counts of the nightly link graph report whose pages or links can be listed.</summary>
public enum LinkGraphProblemType
{
    BelowMinimumInboundLinks,
    BeyondMaximumClickDepth,
    LinksToHiddenPages,
    LinksToRedirects,
    LinksToMissingPages,
}
