using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Core;

/// <summary>The <c>@id</c> values shared by every structured-data node of the site.</summary>
public sealed class StructuredDataIdentifiers(IAbsoluteUrlBuilder absoluteUrlBuilder)
{
    public string Website => absoluteUrlBuilder.Build("/#website");

    public string Organization => absoluteUrlBuilder.Build("/#organization");

    /// <summary>The absolute URL of <paramref name="path"/>.</summary>
    public string ForPage(string path) => absoluteUrlBuilder.Build(path);

    /// <summary>The absolute URL of <paramref name="path"/> followed by <c>#</c> and <paramref name="fragment"/>.</summary>
    public string ForFragment(string path, string fragment) => absoluteUrlBuilder.Build(path) + "#" + fragment;
}
