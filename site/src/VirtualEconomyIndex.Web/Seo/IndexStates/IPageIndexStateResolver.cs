using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.IndexStates;

/// <summary>Looks up the stored index state of a URL path, for page tasks whose read model carries no state.</summary>
public interface IPageIndexStateResolver
{
    /// <summary>Returns the stored state of <paramref name="urlPath"/>, or <see cref="IndexState.Hidden"/> when the path has no row.</summary>
    Task<IndexState> ResolveAsync(string urlPath, CancellationToken cancellationToken);
}
