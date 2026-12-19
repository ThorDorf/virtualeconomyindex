namespace VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob;

/// <summary>
/// The front matter of one Markdown file (product specification section 9.1 and <c>content/README.md</c> section 2). Field
/// names in the file are lower case with hyphens. Every field is read as text or a list so that a wrong value is judged
/// by the mapper, not by the YAML reader; dates stay text until the mapper parses them.
/// </summary>
public sealed record ContentFrontMatter
{
    public string? Title { get; set; }

    public string? WorkingTitle { get; set; }

    public string? Slug { get; set; }

    public string? Description { get; set; }

    public string? Type { get; set; }

    public string? Status { get; set; }

    public string? Game { get; set; }

    public string? Author { get; set; }

    public string? Reviewer { get; set; }

    public string? Reviewed { get; set; }

    public string? Published { get; set; }

    public string? Updated { get; set; }

    public List<string>? Takeaways { get; set; }

    public List<string>? RelatedTools { get; set; }

    public List<string>? RelatedItems { get; set; }

    public List<string>? RelatedTerms { get; set; }

    public List<ContentSource>? Sources { get; set; }

    public string? Disclosure { get; set; }

    public bool? MachineAssisted { get; set; }

    public string? Term { get; set; }

    public string? ShortDefinition { get; set; }

    public string? Marketplace { get; set; }

    public string? Metric { get; set; }

    public List<ContentChange>? Changelog { get; set; }
}

/// <summary>One entry of <c>sources</c>.</summary>
public sealed class ContentSource
{
    public string? Title { get; set; }

    public string? Url { get; set; }
}

/// <summary>One entry of <c>changelog</c>.</summary>
public sealed class ContentChange
{
    public string? Date { get; set; }

    public string? Change { get; set; }
}
