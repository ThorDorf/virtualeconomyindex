namespace VirtualEconomyIndex.Web.Seo.Metadata;

/// <summary>Builds absolute URLs from <c>Seo:PublicOrigin</c>, never from the request.</summary>
public interface IAbsoluteUrlBuilder
{
    /// <summary>Returns the public origin followed by <paramref name="pathAndQuery"/>, which must start with <c>/</c>.</summary>
    string Build(string pathAndQuery);
}
