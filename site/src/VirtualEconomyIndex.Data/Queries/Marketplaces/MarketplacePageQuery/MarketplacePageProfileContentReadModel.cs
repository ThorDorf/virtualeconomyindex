#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>Metadata of the editorial page; the Markdown body is read by the content rendering of workstream WEB.</summary>
public sealed record MarketplacePageProfileContentReadModel(
    string Title,
    string Description,
    string SourcePath,
    string UrlPath,
    DateOnly UpdatedOn);
