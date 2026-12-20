using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.Badge;

/// <summary>
/// A small text label with a role colour (design document section 4.1). The component holds no text of its own: the
/// caller passes the localised label, so it has no resource file.
/// </summary>
public sealed class BadgeViewComponent : ViewComponent
{
    /// <summary>Builds the badge.</summary>
    /// <param name="text">The label text. Required.</param>
    /// <param name="variant">The role colour of the badge.</param>
    public IViewComponentResult Invoke(string text, BadgeVariant variant = BadgeVariant.Neutral)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var model = new BadgeViewModel(text, variant, variant.ToString().ToLowerInvariant());

        return View("/Components/Badge/Default.cshtml", model);
    }
}
