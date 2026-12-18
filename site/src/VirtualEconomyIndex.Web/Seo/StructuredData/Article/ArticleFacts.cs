namespace VirtualEconomyIndex.Web.Seo.StructuredData.Article;

/// <summary>The facts of a hand-written long-form page that its <c>Article</c> node needs.</summary>
/// <param name="Headline">The headline, the same text as the page's visible title heading.</param>
/// <param name="Description">The summary shown on the page.</param>
/// <param name="Path">The canonical path of the page, from the site root.</param>
/// <param name="ImagePaths">Paths of the images shown on the page; empty uses the default social image.</param>
/// <param name="PublishedAtUtc">The first publication time.</param>
/// <param name="ModifiedAtUtc">The last change time; the emitted <c>dateModified</c> is never earlier than <paramref name="PublishedAtUtc"/>.</param>
/// <param name="AuthorName">The author's name; <see langword="null"/> makes the publisher the author.</param>
/// <param name="AuthorPath">The path of the author page; used with <paramref name="AuthorName"/>.</param>
public sealed record ArticleFacts(
    string Headline,
    string Description,
    string Path,
    IReadOnlyList<string> ImagePaths,
    DateTime PublishedAtUtc,
    DateTime ModifiedAtUtc,
    string? AuthorName,
    string? AuthorPath);
