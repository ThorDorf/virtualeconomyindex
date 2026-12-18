namespace VirtualEconomyIndex.Web.Seo.Normalisation;

/// <summary>Applies every URL normalisation rule in one call, so that one redirect reaches the final URL (playbook section 4.3).</summary>
public interface ICanonicalPathResolver
{
    /// <param name="path">The request path, starting with <c>/</c>.</param>
    /// <param name="queryString">The raw query string, with or without the leading <c>?</c>; empty when there is none.</param>
    CanonicalUrl Resolve(string path, string queryString);
}
