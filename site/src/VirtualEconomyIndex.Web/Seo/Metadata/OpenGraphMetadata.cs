namespace VirtualEconomyIndex.Web.Seo.Metadata;

/// <summary>The Open Graph values of a page; rendered into the head by workstream SEO (SEO-024).</summary>
public sealed class OpenGraphMetadata
{
    /// <summary>The <c>og:type</c> value.</summary>
    public string Type { get; set; } = "website";

    /// <summary>Path of the social image, from the site root; <see langword="null"/> uses <c>Seo:DefaultSocialImagePath</c>.</summary>
    public string? ImagePath { get; set; }

    /// <summary>What the picture of a link to this page shows while <see cref="ImagePath"/> is null.</summary>
    public PageShareCard? Card { get; set; }

    public string? ImageAlternativeText { get; set; }

    public DateTime? PublishedAtUtc { get; set; }

    public DateTime? ModifiedAtUtc { get; set; }

    /// <summary>Path of the author page, from the site root.</summary>
    public string? AuthorPath { get; set; }
}
