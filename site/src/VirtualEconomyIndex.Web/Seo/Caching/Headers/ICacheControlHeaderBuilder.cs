namespace VirtualEconomyIndex.Web.Seo.Caching.Headers;

/// <summary>Builds the <c>Cache-Control</c> value of a named output cache policy (architecture section 3.3).</summary>
public interface ICacheControlHeaderBuilder
{
    /// <summary>
    /// Returns <c>public, max-age={Browser}, s-maxage={Shared}</c>, followed by <c>, stale-while-revalidate={n}</c> when
    /// the policy's value is above 0. Throws <see cref="ArgumentException"/> for a name without configuration.
    /// </summary>
    string Build(string policyName);
}
