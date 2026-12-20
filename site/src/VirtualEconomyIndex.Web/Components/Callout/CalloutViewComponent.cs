using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Components.Callout;

/// <summary>
/// A highlighted block inside editorial content (design document section 4.8). The body is rendered content supplied by
/// the caller; this component does not render Markdown (that belongs to the content pipeline).
/// </summary>
public sealed class CalloutViewComponent : ViewComponent
{
    private readonly IStringLocalizer<CalloutViewComponent> localizer;

    public CalloutViewComponent(IStringLocalizer<CalloutViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Builds the callout.</summary>
    /// <param name="body">The content of the callout. Required.</param>
    /// <param name="variant">The variant; <see cref="CalloutVariant.Information"/> by default.</param>
    /// <param name="title">A title that replaces the variant word. <c>null</c> keeps the default: "Warning" and "Key takeaways" for their variants, no title for information.</param>
    public IViewComponentResult Invoke(IHtmlContent body, CalloutVariant variant = CalloutVariant.Information, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(body);

        var defaultTitle = variant switch
        {
            CalloutVariant.Warning => localizer["WarningTitle"].Value,
            CalloutVariant.Takeaways => localizer["TakeawaysTitle"].Value,
            _ => null,
        };

        var iconName = variant switch
        {
            CalloutVariant.Warning => IconNames.AlertTriangle,
            CalloutVariant.Takeaways => IconNames.List,
            _ => IconNames.Info,
        };

        var model = new CalloutViewModel(
            Variant: variant,
            VariantClass: variant.ToString().ToLowerInvariant(),
            IconName: iconName,
            Title: string.IsNullOrWhiteSpace(title) ? defaultTitle : title,
            Body: body);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/Callout/Default.cshtml", model);
    }
}
