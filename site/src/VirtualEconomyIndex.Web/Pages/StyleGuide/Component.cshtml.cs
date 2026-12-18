using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VirtualEconomyIndex.Web.Components.StyleGuide;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide;

[StyleGuidePage]
public sealed class ComponentModel : PageModel
{
    private readonly IStyleGuideExampleCatalogue catalogue;

    public ComponentModel(IStyleGuideExampleCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        this.catalogue = catalogue;
    }

    public StyleGuideExample Example { get; private set; } = null!;

    public IActionResult OnGet(string kebabName)
    {
        var example = catalogue.Find(kebabName);
        if (example is null)
        {
            return NotFound();
        }

        Example = example;
        return Page();
    }
}
