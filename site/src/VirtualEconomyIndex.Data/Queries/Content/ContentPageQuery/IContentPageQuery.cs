#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Content;
#pragma warning restore IDE0130

/// <summary>The metadata of one editorial page, so that the page can render its Markdown file (data model section 7).</summary>
public interface IContentPageQuery
{
    /// <summary>
    /// Returns the metadata of the page at <paramref name="urlPath"/>, which has a leading and a trailing slash. Returns <c>null</c>
    /// when no row has that path or the row is a draft.
    /// </summary>
    Task<ContentPageReadModel?> GetAsync(string urlPath, CancellationToken cancellationToken);
}
