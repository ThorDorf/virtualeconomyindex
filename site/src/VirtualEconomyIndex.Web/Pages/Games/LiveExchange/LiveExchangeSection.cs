using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>The band on the hub of the game with the most expensive sale of the last five minutes, which leads to the page.</summary>
public sealed class LiveExchangeSection(LiveExchangeFeed feed, IOptions<LiveExchangeOptions> options) : IPageSection<GameHubContext>
{
    /// <summary>Below the opening of the hub and the item that the players pay with.</summary>
    public int Order => 150;

    public string PartialPath => "~/Pages/Games/LiveExchange/_LiveExchange.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Hub.Game.Slug == options.Value.GameSlug && await feed.GetAsync(cancellationToken) is { } snapshot
            ? snapshot.Sales.MaxBy(sale => sale.Price)
            : null;
    }
}
