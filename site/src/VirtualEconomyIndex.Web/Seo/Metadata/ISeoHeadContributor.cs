using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Seo.Metadata;

/// <summary>Writes part of the document head from a page's metadata; implemented by SEO-002, SEO-015 and SEO-024.</summary>
public interface ISeoHeadContributor
{
    /// <summary>Contributors write in ascending order.</summary>
    int Order { get; }

    void Contribute(PageMetadata metadata, HttpContext httpContext, IHtmlContentBuilder output);
}
