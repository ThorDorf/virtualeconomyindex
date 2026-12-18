using Microsoft.AspNetCore.Mvc.RazorPages;
using VirtualEconomyIndex.Web.Components.StyleGuide;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide;

[StyleGuidePage]
public sealed class IndexModel : PageModel
{
    private readonly IStyleGuideExampleCatalogue catalogue;

    public IndexModel(IStyleGuideExampleCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        this.catalogue = catalogue;
    }

    public IReadOnlyList<StyleGuideExample> Examples => catalogue.Examples;

    public void OnGet()
    {
    }
}
