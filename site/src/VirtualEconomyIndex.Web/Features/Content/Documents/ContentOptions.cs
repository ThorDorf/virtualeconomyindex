using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Content.Documents;

/// <summary>The <c>Content</c> configuration section as far as content documents are concerned (fragment <c>Configuration/Web.Content.json</c>).</summary>
public sealed class ContentOptions
{
    public const string SectionName = "Content";

    /// <summary>
    /// The folder of the Markdown files, relative to the content root, where the publish workflow copies the repository's
    /// <c>content/</c> folder. In Development, when that folder does not exist, the nearest ancestor of the application
    /// folder that contains <c>content/README.md</c> is used instead (<see cref="ContentRootDirectoryLocator"/>).
    /// </summary>
    [Required]
    public string RootDirectory { get; set; } = "content";

    /// <summary>When true, a file whose front matter says <c>status: draft</c> is returned; it is served <c>noindex</c>.</summary>
    public bool ShowDrafts { get; set; }

    /// <summary>The number of entries of one page of <see cref="IContentDocumentService.ListAsync"/>.</summary>
    [Range(1, 500)]
    public int ListPageSize { get; set; } = 50;
}
