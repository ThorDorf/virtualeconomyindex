namespace VirtualEconomyIndex.Web.Seo.Redirects;

/// <summary>The redirect rules of <c>url_redirects</c>, each resolved to its final path (decision URL-5).</summary>
public interface IRedirectTable
{
    /// <summary>Finds the entry for a normalised path (lower case, with trailing slash).</summary>
    bool TryGet(string normalisedPath, out RedirectEntry entry);
}
