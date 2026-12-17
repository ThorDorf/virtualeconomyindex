using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.Head;

/// <summary>Turns the index state of a page into the content of its robots meta (playbook section 3.6).</summary>
public sealed class RobotsDirectiveResolver
{
    public const string NoIndexNoFollowDirective = "noindex, nofollow";
    public const string IndexableDirective = "index, follow, max-image-preview:large";
    public const string NoIndexFollowDirective = "noindex, follow";

    /// <summary>
    /// The site-wide switch wins, then the override of the page, then the index state. Never returns
    /// <c>nosnippet</c>, <c>max-snippet</c> or <c>noarchive</c> unless a page override contains them.
    /// </summary>
    public string Resolve(PageMetadata metadata, SeoOptions options)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(options);

        if (options.ForceNoIndex)
        {
            return NoIndexNoFollowDirective;
        }

        if (!string.IsNullOrWhiteSpace(metadata.RobotsDirectiveOverride))
        {
            return metadata.RobotsDirectiveOverride;
        }

        return metadata.IndexState == IndexState.Indexable ? IndexableDirective : NoIndexFollowDirective;
    }
}
