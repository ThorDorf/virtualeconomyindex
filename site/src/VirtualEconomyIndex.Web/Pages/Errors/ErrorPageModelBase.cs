using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VirtualEconomyIndex.Web.Pages.Errors;

/// <summary>
/// The base of both error pages. The status code pages middleware re-executes the failed request with its original
/// method, so a POST to an unknown address reaches the 404 page as a POST: every method answers with the page and
/// leaves the status code alone, and the antiforgery check is skipped (otherwise the visitor would see 400).
/// </summary>
[IgnoreAntiforgeryToken]
public abstract class ErrorPageModelBase : PageModel
{
    public IActionResult OnGet() => Page();

    public IActionResult OnPost() => Page();

    public IActionResult OnPut() => Page();

    public IActionResult OnPatch() => Page();

    public IActionResult OnDelete() => Page();
}
