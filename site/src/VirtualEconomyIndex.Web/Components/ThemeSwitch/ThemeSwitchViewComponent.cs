using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.ThemeSwitch;

/// <summary>
/// The header menu that sets the theme and the change palette (design document section 4.6). It has no parameters, writes
/// no cookie and reads none: public HTML is identical for every visitor (decision HOST-2) and <c>theme-switch.js</c>
/// applies the choice on the client.
/// </summary>
public sealed class ThemeSwitchViewComponent : ViewComponent
{
    private readonly IStringLocalizer<ThemeSwitchViewComponent> localizer;

    public ThemeSwitchViewComponent(IStringLocalizer<ThemeSwitchViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Renders the menu.</summary>
    public IViewComponentResult Invoke()
    {
        var model = new ThemeSwitchViewModel(
            localizer["TriggerLabel"].Value,
            localizer["Dark"].Value,
            localizer["Light"].Value,
            localizer["MatchSystem"].Value,
            localizer["ChangePaletteLabel"].Value);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/ThemeSwitch/Default.cshtml", model);
    }
}
