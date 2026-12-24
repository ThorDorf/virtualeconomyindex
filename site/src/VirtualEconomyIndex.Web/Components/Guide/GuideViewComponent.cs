using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Games.Markets;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

namespace VirtualEconomyIndex.Web.Components.Guide;

/// <summary>
/// The guide through the site: a few stops on real pages of the game the visitor is in. The markup is a template, so nothing shows and
/// nothing is read without the script. It stands on every page, error pages too, so a failed read leaves it out.
/// </summary>
public sealed partial class GuideViewComponent(
    INavigationService navigationService,
    GameFaces gameFaces,
    IFileVersionProvider fileVersions,
    IStringLocalizer<GuideViewComponent> text,
    IOptions<GuideOptions> options,
    ILogger<GuideViewComponent> logger) : ViewComponent
{
    private const string StyleSheetPath = "/styles/guide.css";

    public async Task<IViewComponentResult> InvokeAsync()
    {
        try
        {
            var cancellationToken = HttpContext.RequestAborted;
            var games = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
            var hub = GameNavigation.HubOf(games, ViewData[LayoutViewDataKeys.CurrentGameSlug] as string);
            var guidedHub = hub ?? GameHubPaths.Hub(options.Value.GameSlug);
            var pages = GameNavigation.PagesOf(await navigationService.GetEntriesAsync(NavigationArea.Game, cancellationToken), guidedHub);
            var gameSlug = guidedHub.Trim('/');
            var star = (await gameFaces.GetAsync(cancellationToken)).GetValueOrDefault(gameSlug)?.Showpiece;
            var path = HttpContext.Request.Path.Value;

            var stops = new List<GuideStop>();
            void Add(string key, string? page, string target)
            {
                if (page is not null)
                {
                    stops.Add(new GuideStop(page, target, text[key].Value, text[key + "Text"].Value));
                }
            }

            string? InPlaceOf(string section) => pages.FirstOrDefault(entry => entry.InPlaceOf == section)?.Path;
            if (hub is null)
            {
                Add("Choose", "/", ".home-games");
            }

            Add("Switch", guidedHub, ".games-menu__trigger");
            Add("Database", pages.FirstOrDefault(entry => entry.Path == GameHubPaths.AllItems(gameSlug))?.Path, ".jump-row|.page-opening");
            var itemPath = star is null ? null : HomeModel.ItemPath(gameSlug, star.ItemSlug);
            if (InPlaceOf(MarketsPaths.Section) is { } markets)
            {
                Add("Shops", itemPath, ".marketplace-comparison-table|.item-front");
                Add("Markets", markets, ".markets__trade");
            }
            else
            {
                Add("Item", itemPath, "[data-enhance~=stage-graph]|.item-front");
            }

            Add("Play", InPlaceOf(HigherOrLowerPaths.Default), ".price-game__choices|main h1");
            Add("Keep", IndexModel.PagePath, ".watchlist__head");
            return View("/Components/Guide/Guide.cshtml", new GuideViewModel(stops, path == "/" || path == hub, options.Value.OfferCount, fileVersions.AddFileVersionToPath(HttpContext.Request.PathBase, StyleSheetPath)));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnreadable(exception);
            return Content(string.Empty);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The guide is left out because the pages of the game could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
