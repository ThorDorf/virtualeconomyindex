using System.Text.Json.Nodes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo;

/// <summary>
/// Everything a public page tells search engines (architecture section 3.1 rule 3). A page model fills it; the head,
/// the index-state filter and the rest of workstream SEO read it.
/// </summary>
public sealed class PageMetadata
{
    /// <summary>The complete <c>&lt;title&gt;</c> text.</summary>
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>The canonical path with leading and trailing slash; may end in <c>?page=&lt;n&gt;</c> for a page number of 2 or more.</summary>
    public string CanonicalPath { get; set; } = string.Empty;

    /// <summary>The index state of the page (decision SEO-2). <see cref="IndexState.NoIndex"/> by default, so a page that forgets to set it is never indexable.</summary>
    public IndexState IndexState { get; set; } = IndexState.NoIndex;

    /// <summary>A robots directive that replaces the one derived from <see cref="IndexState"/>.</summary>
    public string? RobotsDirectiveOverride { get; set; }

    public IReadOnlyList<BreadcrumbEntry> Breadcrumb { get; set; } = [];

    /// <summary>The structured-data objects of the page, emitted in one <c>@graph</c>.</summary>
    public IList<JsonObject> StructuredData { get; } = new List<JsonObject>();

    /// <summary>Output cache tags of the page; ordinal comparison.</summary>
    public ISet<string> CacheTags { get; } = new HashSet<string>(StringComparer.Ordinal);

    public DateTime? ContentModifiedAtUtc { get; set; }

    public OpenGraphMetadata OpenGraph { get; } = new();

    /// <summary>The page number of a paged list; 1 for the first page.</summary>
    public int PageNumber { get; set; } = 1;
}
