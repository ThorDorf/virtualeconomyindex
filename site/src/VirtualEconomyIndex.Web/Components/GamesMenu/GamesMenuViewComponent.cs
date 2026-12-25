using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.SiteHeader;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>
/// The one menu of the header (design document section 4.6): closed it names the game of the page, open it shows every game as a
/// picture and every page that has no word of its own in the bar. It opens without JavaScript; the menu script closes it on Escape
/// and on a click outside.
/// </summary>
public sealed class GamesMenuViewComponent(IStringLocalizer<GamesMenuViewComponent> localizer) : ViewComponent
{
    /// <param name="header">The header it stands in.</param>
    public IViewComponentResult Invoke(SiteHeaderViewModel header)
    {
        ArgumentNullException.ThrowIfNull(header);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/GamesMenu/Default.cshtml", new GamesMenuViewModel(header, localizer["Games"].Value, localizer["AllGames"].Value));
    }
}
