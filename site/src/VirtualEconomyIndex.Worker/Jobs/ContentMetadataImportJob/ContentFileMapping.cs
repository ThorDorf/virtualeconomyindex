using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob;

public enum ContentFileMappingOutcome
{
    /// <summary>The file becomes a <c>content_pages</c> row.</summary>
    Mapped,

    /// <summary>The file holds text for a tool page or a static page; those rows belong to other workstreams.</summary>
    Skipped,

    /// <summary>A required field is missing or a value is wrong; the previous row, if any, is kept.</summary>
    Invalid,
}

/// <summary>The outcome of mapping one file's front matter to a <c>content_pages</c> row (ING-046 step 3 and 4).</summary>
public sealed record ContentFileMapping(
    ContentFileMappingOutcome Outcome,
    string? Problem = null,
    ContentType? ContentType = null,
    string? UrlPath = null,
    string? Title = null,
    string? Description = null,
    string? AuthorSlug = null,
    string? GameSlug = null,
    string? RelatedEntityType = null,
    DateOnly? PublishedOn = null,
    DateOnly UpdatedOn = default,
    bool IsDraft = false)
{
    public static ContentFileMapping Invalid(string problem) => new(ContentFileMappingOutcome.Invalid, problem);

    public static ContentFileMapping Skipped() => new(ContentFileMappingOutcome.Skipped);
}
