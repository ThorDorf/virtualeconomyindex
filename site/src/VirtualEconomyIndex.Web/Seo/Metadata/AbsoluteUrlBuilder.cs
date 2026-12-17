using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.Metadata;

public sealed class AbsoluteUrlBuilder(IOptions<SeoOptions> options) : IAbsoluteUrlBuilder
{
    private readonly string publicOrigin = options.Value.PublicOrigin;

    public string Build(string pathAndQuery)
    {
        ArgumentNullException.ThrowIfNull(pathAndQuery);
        if (!pathAndQuery.StartsWith('/'))
        {
            throw new ArgumentException("The path must start with '/'.", nameof(pathAndQuery));
        }

        return publicOrigin + pathAndQuery;
    }
}
