#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>The metadata of the Markdown release page; the body stays in the file named by <paramref name="SourcePath"/>.</summary>
public sealed record UpdatePageContentReadModel(
    string Title,
    string Description,
    string SourcePath,
    string UrlPath,
    string? AuthorSlug,
    DateOnly? PublishedOn,
    DateOnly UpdatedOn);
