using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VirtualEconomyIndex.Web.Seo;

/// <summary>The base class of every public page model (architecture section 3.1 rule 3).</summary>
public abstract class PublicPageModel : PageModel
{
    public PageMetadata Metadata { get; } = new();
}
