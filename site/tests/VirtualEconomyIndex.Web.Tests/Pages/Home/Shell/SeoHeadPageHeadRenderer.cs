using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

/// <summary>
/// Stands in for the layout wiring of task DES-075 (<c>&lt;seo-head /&gt;</c> in place of the default head renderer), which has
/// not been merged yet: it writes the head of a <see cref="PublicPageModel"/> by calling every <see cref="ISeoHeadContributor"/>,
/// exactly as the tag helper does, so a page test can assert the title, canonical link, robots meta and JSON-LD of its metadata.
/// </summary>
internal sealed class SeoHeadPageHeadRenderer(IEnumerable<ISeoHeadContributor> contributors) : IPageHeadRenderer
{
    public ValueTask<IHtmlContent> RenderAsync(ViewContext viewContext, CancellationToken cancellationToken)
    {
        var content = new HtmlContentBuilder();
        if (viewContext.ViewData.Model is PublicPageModel page)
        {
            foreach (var contributor in contributors.OrderBy(contributor => contributor.Order))
            {
                contributor.Contribute(page.Metadata, viewContext.HttpContext, content);
            }
        }

        return ValueTask.FromResult<IHtmlContent>(content);
    }
}
