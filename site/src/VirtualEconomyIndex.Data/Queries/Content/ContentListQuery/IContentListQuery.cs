using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Content;
#pragma warning restore IDE0130

/// <summary>One page of the editorial metadata of one content type (data model section 7, row <c>ContentList</c>).</summary>
public interface IContentListQuery
{
    /// <summary>
    /// Returns one page of the published pages of <paramref name="contentType"/>, newest first; drafts are excluded. Never returns
    /// <c>null</c>: a content type without pages returns an empty list with a total count of 0.
    /// </summary>
    Task<ContentListReadModel> GetAsync(ContentType contentType, PagedRequest page, CancellationToken cancellationToken);
}
