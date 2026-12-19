using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob;

/// <summary>The <c>Content</c> configuration section, with its default in <c>Configuration/Worker.ContentMetadataImportJob.json</c>.</summary>
public sealed class ContentMetadataImportJobOptions
{
    public const string SectionName = "Content";

    /// <summary>
    /// The folder of the Markdown files. A relative path is resolved against the application folder, where the publish
    /// workflow copies the repository's <c>content/</c> folder; an absolute path is used as it is.
    /// </summary>
    [Required(AllowEmptyStrings = false)]
    public string Directory { get; set; } = string.Empty;
}
