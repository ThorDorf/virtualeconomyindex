using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.FormField;

/// <summary>
/// The list of links to every field with an error (design document section 4.7). It renders nothing while
/// <c>ModelState</c> is valid; <c>form-validation.js</c> moves focus to it after a failed post.
/// </summary>
public sealed class FormErrorSummaryViewComponent : ViewComponent
{
    private readonly IStringLocalizer<FormErrorSummaryViewComponent> localizer;

    public FormErrorSummaryViewComponent(IStringLocalizer<FormErrorSummaryViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Renders the summary.</summary>
    public IViewComponentResult Invoke()
    {
        var entries = new List<FormErrorSummaryEntry>();
        foreach (var (key, state) in ViewData.ModelState)
        {
            if (state.Errors.Count == 0)
            {
                continue;
            }

            var message = state.Errors[0].ErrorMessage;
            entries.Add(new FormErrorSummaryEntry(
                string.IsNullOrEmpty(key) ? null : FormFieldIdentifier.FromName(key),
                string.IsNullOrWhiteSpace(message) ? localizer["InvalidValue"].Value : message));
        }

        if (entries.Count == 0)
        {
            return Content(string.Empty);
        }

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/FormField/FormErrorSummary.cshtml", new FormErrorSummaryViewModel(localizer["Title"].Value, entries));
    }
}
