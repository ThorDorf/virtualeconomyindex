#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Site;
#pragma warning restore IDE0130

/// <summary>The index state of one URL path, for the robots meta tag and the 404 decision (data model section 7).</summary>
public interface IPageIndexStateQuery
{
    /// <summary>Returns the state of <paramref name="urlPath"/>, or <c>null</c> when the path has no row.</summary>
    Task<PageIndexStateReadModel?> GetAsync(string urlPath, CancellationToken cancellationToken);
}
