using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Features.Content.Documents;

/// <summary>Returns published content files as front matter plus rendered body, and lists of their metadata.</summary>
public interface IContentDocumentService
{
    /// <summary>
    /// Returns the document served at <paramref name="urlPath"/>, or <c>null</c> when no stored row has that path, when the
    /// file is a draft and <see cref="ContentOptions.ShowDrafts"/> is false, when the stored source path does not resolve to
    /// a file inside the content folder, or when the file is missing or cannot be parsed.
    /// </summary>
    Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken);

    /// <summary>
    /// Like <see cref="GetByUrlPathAsync"/> without building the body. Use it for every page that only links to the document
    /// or lists it.
    /// </summary>
    Task<ContentOutline?> GetOutlineAsync(string urlPath, CancellationToken cancellationToken);

    /// <summary>
    /// Returns one page (from 1) of the published pages of <paramref name="contentType"/>, in the order of the list query; an
    /// empty list past the last page. Drafts are never listed.
    /// </summary>
    Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken);
}
