using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

internal static class StructuredDataTestSupport
{
    public static StructuredDataIdentifiers CreateIdentifiers()
    {
        var options = Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" });
        return new StructuredDataIdentifiers(new AbsoluteUrlBuilder(options));
    }
}
