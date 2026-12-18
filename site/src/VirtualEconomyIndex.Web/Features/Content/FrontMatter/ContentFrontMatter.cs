namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>
/// The typed front matter of a content file: one property per row of specification section 9.1, plus
/// <see cref="Reviewed"/> and <see cref="WorkingTitle"/> from <c>content/README.md</c> section 2. A key that is absent
/// or empty in the file gives an empty string, <c>null</c> or an empty list; <see cref="ContentFrontMatterValidator"/>
/// decides which absences break a rule. The YAML names are the hyphenated names of the table.
/// </summary>
public sealed record ContentFrontMatter
{
    /// <summary>YAML <c>title</c>.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>YAML <c>working-title</c>.</summary>
    public string? WorkingTitle { get; init; }

    /// <summary>YAML <c>slug</c>.</summary>
    public string Slug { get; init; } = string.Empty;

    /// <summary>YAML <c>description</c>.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>YAML <c>type</c>.</summary>
    public ContentFileType Type { get; init; }

    /// <summary>YAML <c>status</c>.</summary>
    public ContentStatus Status { get; init; }

    /// <summary>YAML <c>game</c>.</summary>
    public ContentGame? Game { get; init; }

    /// <summary>YAML <c>author</c>: slug of a file in <c>content/authors/</c>.</summary>
    public string? Author { get; init; }

    /// <summary>YAML <c>reviewer</c>: slug of a file in <c>content/authors/</c>.</summary>
    public string? Reviewer { get; init; }

    /// <summary>YAML <c>reviewed</c>: date of the review pass.</summary>
    public DateOnly? Reviewed { get; init; }

    /// <summary>YAML <c>published</c>.</summary>
    public DateOnly? Published { get; init; }

    /// <summary>YAML <c>updated</c>.</summary>
    public DateOnly? Updated { get; init; }

    /// <summary>YAML <c>takeaways</c>.</summary>
    public IReadOnlyList<string> Takeaways { get; init; } = [];

    /// <summary>YAML <c>related-tools</c>.</summary>
    public IReadOnlyList<string> RelatedTools { get; init; } = [];

    /// <summary>YAML <c>related-items</c>.</summary>
    public IReadOnlyList<string> RelatedItems { get; init; } = [];

    /// <summary>YAML <c>related-terms</c>.</summary>
    public IReadOnlyList<string> RelatedTerms { get; init; } = [];

    /// <summary>YAML <c>sources</c>.</summary>
    public IReadOnlyList<ContentSource> Sources { get; init; } = [];

    /// <summary>YAML <c>disclosure</c>.</summary>
    public ContentDisclosure? Disclosure { get; init; }

    /// <summary>YAML <c>machine-assisted</c>; false when the key is absent.</summary>
    public bool MachineAssisted { get; init; }

    /// <summary>YAML <c>term</c> of a glossary file.</summary>
    public string? Term { get; init; }

    /// <summary>YAML <c>short-definition</c> of a glossary file.</summary>
    public string? ShortDefinition { get; init; }

    /// <summary>YAML <c>marketplace</c> of a marketplace file.</summary>
    public string? Marketplace { get; init; }

    /// <summary>YAML <c>metric</c> of a methodology file.</summary>
    public string? Metric { get; init; }

    /// <summary>YAML <c>changelog</c> of a methodology file.</summary>
    public IReadOnlyList<ContentChangelogEntry> Changelog { get; init; } = [];
}
