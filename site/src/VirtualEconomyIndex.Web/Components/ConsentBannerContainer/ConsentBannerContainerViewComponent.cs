using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Consent;

namespace VirtualEconomyIndex.Web.Components.ConsentBannerContainer;

/// <summary>
/// The site's own cookie choice (decision MON-6), used until advertising needs a platform certified by Google. The HTML is
/// identical for every visitor and hidden; <c>consent.js</c> shows it to a visitor who has not chosen yet.
/// </summary>
public sealed class ConsentBannerContainerViewComponent(
    IStringLocalizer<ConsentBannerContainerViewComponent> localizer,
    IOptions<ConsentOptions> options) : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        var consent = options.Value;
        if (!consent.AppliesTo(HttpContext.RequestedPath()))
        {
            return Content(string.Empty);
        }

        var model = new ConsentBannerContainerViewModel(
            consent.BannerVersion,
            consent.MaximumAgeDays,
            localizer["Label"].Value,
            localizer["Text"].Value,
            localizer["Withdraw"].Value,
            localizer["PolicyLink"].Value,
            localizer["Decline"].Value,
            localizer["Accept"].Value);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/ConsentBannerContainer/Default.cshtml", model);
    }
}
