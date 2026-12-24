using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>
/// <c>/osrs/live/</c>: what the players traded in the newest five minutes, passing by over the next five. The source gives an
/// average per item and no time of a single trade, so the order within the five minutes is chosen by the script, and the page says so.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Home)]
public sealed class LiveExchangeModel(
    LiveExchangeFeed feed,
    IGameListQuery gameListQuery,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IOptions<LiveExchangeOptions> options,
    IStringLocalizer<LiveExchangeModel> text) : PublicPageModel
{
    public IStringLocalizer<LiveExchangeModel> Text => text;

    public LiveExchangeOptions Settings => options.Value;

    /// <summary>Null while the source is silent.</summary>
    public LiveExchangeSnapshot? Snapshot { get; private set; }

    /// <summary>The most expensive items of the five minutes.</summary>
    public IReadOnlyList<LiveExchangeSale> Listed { get; private set; } = [];

    /// <summary>The sale that opens the page.</summary>
    public LiveExchangeSale? Largest { get; private set; }

    public async Task<IActionResult> OnGetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (gameSlug != Settings.GameSlug || (await gameListQuery.GetAsync(cancellationToken)).Games.FirstOrDefault(game => game.Slug == gameSlug) is not { } game)
        {
            return NotFound();
        }

        Snapshot = await feed.GetAsync(cancellationToken) is { } snapshot && snapshot.Sales.Count >= Settings.MinimumSaleCount ? snapshot : null;
        Largest = Snapshot?.Sales.MaxBy(sale => sale.Price);
        Listed = [.. (Snapshot?.Sales ?? []).OrderByDescending(sale => sale.Price).Take(Settings.ListedSaleCount)];

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(gameSlug, game.GameIdentifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription"].Value;
        Metadata.CanonicalPath = LiveExchangePaths.Of(gameSlug);
        Metadata.IndexState = Snapshot is null ? IndexState.NoIndex : IndexState.Indexable;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(game.Name, GameHubPaths.Hub(gameSlug)),
            new BreadcrumbEntry(text["LinkText"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        Metadata.OpenGraph.Card = new PageShareCard(
            text["ShareCardTitle"].Value,
            Listed.Select(sale => DollarsOf(sale.Price) is { } dollars
                ? new PageShareCardTile(sale.ImageSourceUrl, dollars)
                : formatter.Priced(sale.ImageSourceUrl, sale.Price)));
        return Page();
    }

    /// <summary>A whole number of coins or items, such as 1,384,536,053.</summary>
    public static string NumberOf(decimal value) => Math.Round(value, MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture);

    public static string PlainNumberOf(decimal value) => Math.Round(value, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);

    /// <summary>What the coins cost in bonds, such as $1,303 or $7.54; null while the price of a bond is unknown.</summary>
    public string? DollarsOf(decimal coins) =>
        DollarNumberOf(coins) is { } dollars ? dollars.ToString(dollars >= 100m ? "$#,##0" : "$0.00", CultureInfo.InvariantCulture) : null;

    public decimal? DollarNumberOf(decimal coins) =>
        Snapshot?.CoinsPerBond is { } coinsPerBond and > 0m ? Math.Round(coins / coinsPerBond * Settings.BondDollars, 2) : null;

    public string NameOf(LiveExchangeSale sale)
    {
        ArgumentNullException.ThrowIfNull(sale);
        return sale.Count > 1 ? text["Several", NumberOf(sale.Count), sale.Name].Value : sale.Name;
    }
}
