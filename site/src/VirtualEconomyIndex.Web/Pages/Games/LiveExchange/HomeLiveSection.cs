using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>The real sales of the last minutes pass by on the home page; the row leads to the page that shows them live.</summary>
public sealed class HomeLiveSection(LiveExchangeFeed feed, IOptions<LiveExchangeOptions> options) : IPageSection<HomePageContext>
{
    /// <summary>Below the moves of the week and above the games to play.</summary>
    public int Order => 550;

    public string PartialPath => "~/Pages/Games/LiveExchange/_HomeLive.cshtml";

    public async ValueTask<object?> BuildModelAsync(HomePageContext context, CancellationToken cancellationToken) =>
        await feed.GetAsync(cancellationToken) is { } snapshot && snapshot.Sales.Count >= options.Value.HomeFewestSales ? snapshot : null;
}
