namespace VirtualEconomyIndex.Data.Queries.Site;

/// <summary>Every redirect rule of <c>url_redirects</c>, for the redirect middleware (decision URL-5).</summary>
public interface IRedirectsQuery
{
    /// <summary>Returns every redirect rule keyed by its source path. Never <c>null</c>; empty when there are no rules.</summary>
    Task<RedirectsReadModel> GetAsync(CancellationToken cancellationToken);
}
