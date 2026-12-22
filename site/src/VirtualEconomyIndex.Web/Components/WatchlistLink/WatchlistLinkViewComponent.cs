using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;

namespace VirtualEconomyIndex.Web.Components.WatchlistLink;

/// <summary>
/// The star in the header that leads to the watchlist. It also carries what <c>watch-button.js</c> needs on every page: the
/// texts, the most entries a list may have and which addresses can be watched.
/// </summary>
public sealed class WatchlistLinkViewComponent(IOptions<WatchlistOptions> options) : ViewComponent
{
    public IViewComponentResult Invoke() =>
        View("/Components/WatchlistLink/Default.cshtml", new WatchlistLinkViewModel(
            IndexModel.PagePath,
            HttpContext.Request.Path == IndexModel.PagePath,
            options.Value.MaximumEntries,
            WatchedAddress.Pattern));
}
