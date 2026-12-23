using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>
/// <c>/account/watchlist/</c>: the items this browser watches, without an account. The list is in the browser only (key
/// <c>watchlist</c>), so the page arrives empty and <c>watchlist.js</c> posts the list to get it back with prices. The post reads
/// and changes nothing, so it needs no anti-forgery token; it is a post to keep the list out of addresses and server logs. With an
/// account, <c>watchlist-account.js</c> also keeps the list the same as the one in the account. That post does change something,
/// and is safe without a token because another site can neither send JSON here nor get the session cookie sent along.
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
    ISavedWatchlistService savedWatchlistService,
    IConfiguration configuration,
    TimeProvider timeProvider) : PublicPageModel
{
    public const string PagePath = "/account/watchlist/";

    /// <summary>Where <c>watchlist-account.js</c> sends the list.</summary>
    public const string AccountAddress = PagePath + "?handler=Account";

    /// <summary>Where <c>daily-game.js</c> sends the list to show on the front page what changed since the last visit.</summary>
    public const string SinceAddress = PagePath + "?handler=Since";

    /// <summary>Room for a full list of the longest addresses.</summary>
    private const int MaximumRequestBytes = 512 * 1024;

    /// <summary>Items worth watching, for the first star and for the next one.</summary>
    public IReadOnlyList<ItemGridEntry> Suggestions { get; private set; } = [];

    /// <summary>The end of the page, or null while no item has a price.</summary>
    public PlayPair? PlayPair { get; private set; }

    /// <summary>The signed-in account, or null.</summary>
    public long? AccountIdentifier => HasAccounts ? AccountPageModel.UserIdentifierOf(User) : null;

    /// <summary>True when the visitor can sign in to have the list on every device.</summary>
    public bool OffersSignIn => HasAccounts && AccountIdentifier is null;

    private bool HasAccounts => configuration.GetValue<bool>(AccountsOptions.FeatureKey);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var overview = await homePageQuery.GetAsync(cancellationToken);
        Suggestions = overview.TopItems
            .OrderBy(item => string.IsNullOrWhiteSpace(item.ImageSourceUrl))
            .Take(options.Value.SuggestionCount)
            .Select(item => new ItemGridEntry(
                item.ItemName,
                HomeModel.ItemPath(item.GameSlug, item.ItemSlug),
                item.ImageSourceUrl,
                item.ReferencePrice.Amount,
                item.ChangePercent24Hours,
                text["Window24Hours"].Value))
            .ToList();

        // The first pictures already lead the suggestions above, so the pair takes the last two.
        var pictures = overview.TopItems.Select(item => item.ImageSourceUrl).Where(url => !string.IsNullOrWhiteSpace(url)).TakeLast(2).ToList();
        PlayPair = overview.TopItems.Count == 0 ? null : new PlayPair(pictures.LastOrDefault(), pictures.FirstOrDefault(), overview.TopItems[0].GameSlug);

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

    /// <summary>
    /// The starred items that changed most since <paramref name="since"/>, the day of the last visit, which the browser keeps; without
    /// it, over 24 hours. No content while there is nothing to show.
    /// </summary>
    public async Task<IActionResult> OnPostSinceAsync([FromBody] WatchlistRequest? list, [FromQuery] string? since, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || list?.Entries is null)
        {
            return BadRequest();
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        DateOnly? lastVisit = DateOnly.TryParseExact(since, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day < today ? day : null;
        var requests = list.Entries
            .Where(entry => WatchedAddress.IsValid(entry?.Path))
            .DistinctBy(entry => entry.Path, StringComparer.Ordinal)
            .Take(options.Value.MaximumEntries)
            .Select(entry => new WatchedItemRequest(entry.Path!, lastVisit ?? today))
            .ToList();
        var items = await watchedItemsQuery.GetAsync(requests, 1, cancellationToken);
        return viewBuilder.BuildSince(items, lastVisit, options.Value.FrontPageItemCount) is { Items.Count: > 0 } view
            ? Partial("_SinceLastVisit", view)
            : new NoContentResult();
    }

    public async Task<IActionResult> OnPostAccountAsync([FromBody] AccountWatchlistRequest? list, CancellationToken cancellationToken)
    {
        if (AccountIdentifier is not { } account)
        {
            return NotFound();
        }

        if (!ModelState.IsValid || list?.Entries is null)
        {
            return BadRequest();
        }

        var entries = list.Entries
            .Where(entry => WatchedAddress.IsValid(entry?.Path))
            .DistinctBy(entry => entry.Path, StringComparer.Ordinal)
            .Take(options.Value.MaximumEntries)
            .Select(entry => new SavedWatchlistEntry(entry.Path!, entry.AddedAt))
            .ToList();

        // A browser can know its old list and what it added since.
        var known = (list.Known ?? []).Where(WatchedAddress.IsValid).Take(options.Value.MaximumEntries * 2).Select(path => path!).ToList();
        return await savedWatchlistService.MergeAsync(account, entries, known, cancellationToken) is { } merged
            ? new JsonResult(new { version = 1, entries = merged })
            : NotFound();
    }

    /// <summary>A clock that is ahead must not put an entry into the future.</summary>
    private static DateOnly Earlier(DateOnly first, DateOnly second) => first < second ? first : second;
}
