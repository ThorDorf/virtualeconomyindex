namespace VirtualEconomyIndex.Web.Seo.QueryParameters;

public interface ICanonicalPathBuilder
{
    /// <summary>Returns the canonical path and query for a bare path and the request query (decision URL-4).</summary>
    string Build(string barePath, IQueryCollection query);
}
