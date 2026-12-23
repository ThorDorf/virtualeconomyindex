using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>
/// <c>/account/watchlist/</c>: the items this browser watches, without an account. The list is in the browser only (key
/// <c>watchlist</c>), so the page arrives empty and <c>watchlist.js</c> posts the list to get it back with prices. The post reads
/// and changes nothing, so it needs no anti-forgery token; it is a post to keep the list out of addresses and server logs.
/// </summary>
[EnableRateLimiting(RateLimitingPolicyNames.Search)]
[IgnoreAntiforgeryToken]
[RequestSizeLimit(MaximumRequestBytes)]
public sealed class IndexModel(
    IWatchedItemsQuery watchedItemsQuery,
    IHomePageQuery homePageQuery,
    WatchlistViewBuilder viewBuilder,
    IStringLocalizer<IndexModel> text,
    IOptions<WatchlistOptions> options,
    TimeProvider timeProvider) : PublicPageModel
{
    public const string PagePath = "/account/watchlist/";

    /// <summary>Room for a full list of the longest addresses.</summary>
    private const int MaximumRequestBytes = 512 * 1024;

    /// <summary>Items worth watching, for the first star and for the next one.</summary>
    public IReadOnlyList<ItemGridEntry> Suggestions { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var overview = await homePageQuery.GetAsync(cancellationToken);
        Suggestions = overview.TopItems
            .Where(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl))
            .Take(options.Value.SuggestionCount)
            .Select(item => new ItemGridEntry(
                item.ItemName,
                HomeModel.ItemPath(item.GameSlug, item.ItemSlug),
                item.ImageSourceUrl,
                item.ReferencePrice.Amount,
                item.ChangePercent24Hours,
                text["Window24Hours"].Value))
            .ToList();

        Metadata.Title = text["Title"].Value;
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.RobotsDirectiveOverride = "noindex, nofollow";
        this.HideAdvertising();
    }

    public async Task<IActionResult> OnPostAsync([FromBody] WatchlistRequest? list, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || list?.Entries is null)
        {
            return BadRequest();
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var requests = list.Entries
            .Where(entry => WatchedAddress.IsValid(entry?.Path))
            .DistinctBy(entry => entry.Path, StringComparer.Ordinal)
            .Take(options.Value.MaximumEntries)
            .Select(entry => new WatchedItemRequest(entry.Path!, Earlier(DateOnly.FromDateTime(entry.AddedAt.UtcDateTime), today)))
            .ToList();
        var items = await watchedItemsQuery.GetAsync(requests, options.Value.HistoryDays, cancellationToken);
        return Partial("_WatchedItems", viewBuilder.Build(items, requests.Select(request => request.Path).ToList()));
    }

    /// <summary>A clock that is ahead must not put an entry into the future.</summary>
    private static DateOnly Earlier(DateOnly first, DateOnly second) => first < second ? first : second;
}
