using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.Breadcrumb;

/// <summary>
/// The visible breadcrumb trail (design document section 4.5). Emits no structured data: the <c>BreadcrumbList</c> node
/// is written once in the head by the SEO workstream (decision SEO-4).
/// </summary>
public sealed class BreadcrumbViewComponent : ViewComponent
{
    private readonly IStringLocalizer<BreadcrumbViewComponent> localizer;

    public BreadcrumbViewComponent(IStringLocalizer<BreadcrumbViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Renders the trail; an empty trail renders nothing.</summary>
    public IViewComponentResult Invoke(IReadOnlyList<BreadcrumbItem> trail)
    {
        ArgumentNullException.ThrowIfNull(trail);

        if (trail.Count == 0)
        {
            return Content(string.Empty);
        }

        var lastIndex = trail.Count - 1;
        var items = trail
            .Select((item, index) => index == lastIndex
                ? new BreadcrumbViewItem(item.Text, null, IsCurrent: true)
                : new BreadcrumbViewItem(item.Text, item.Url, IsCurrent: false))
            .ToList();

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/Breadcrumb/Default.cshtml", new BreadcrumbViewModel(localizer["NavigationLabel"].Value, items));
    }
}
