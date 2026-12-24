using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Play.MySteamItems;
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
    GameFaces gameFaces,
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
    private const int MaximumRequestBytes = 1024 * 1024;

    /// <summary>Items worth watching, for the first star and for the next one.</summary>
    public IReadOnlyList<ItemGridEntry> Suggestions { get; private set; } = [];

    /// <summary>The end of the page, or null while no item has a price.</summary>
    public PlayPair? PlayPair { get; private set; }

    /// <summary>The signed-in account, or null.</summary>
    public long? AccountIdentifier => HasAccounts ? AccountPageModel.UserIdentifierOf(User) : null;

    /// <summary>True when "My Steam items" can fill the list.</summary>
    public bool OffersSteam => configuration.GetValue<bool>(MySteamItemsOptions.EnabledKey);

    /// <summary>The largest number the browser accepts for one item.</summary>
    public long MaximumQuantity => options.Value.MaximumQuantity;

    /// <summary>True when the visitor can sign in to have the list on every device.</summary>
    public bool OffersSignIn => HasAccounts && AccountIdentifier is null;

    private bool HasAccounts => configuration.GetValue<bool>(AccountsOptions.FeatureKey);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var overview = await homePageQuery.GetAsync(cancellationToken);
        // The best known item of every game first, so that nobody has to play the game with the dearest items.
        var famous = (await gameFaces.GetAsync(cancellationToken)).Values
            .Where(face => !face.FillsTile)
            .Select(face => face.Showpiece)
            .OfType<GameShowpieceReadModel>()
            .Where(item => item.IsItemPageServed && ItemDrawing.RealPicture(item.ImageSourceUrl) is { Length: > 0 })
            .Select(item => new ItemGridEntry(
                item.ItemName,
                HomeModel.ItemPath(item.GameSlug, item.ItemSlug),
                item.ImageSourceUrl,
                item.Price,
                CurrencyCode: item.CurrencyCode));
        Suggestions = famous.Concat(overview.TopItems
            .OrderBy(item => string.IsNullOrWhiteSpace(item.ImageSourceUrl))
            .Select(item => new ItemGridEntry(
                item.ItemName,
                HomeModel.ItemPath(item.GameSlug, item.ItemSlug),
                item.ImageSourceUrl,
                item.ReferencePrice.Amount,
                item.ChangePercent24Hours,
                text["Window24Hours"].Value)))
            .DistinctBy(item => item.Url)
            .Take(options.Value.SuggestionCount)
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
        var entries = Clean(list.Entries);
        var requests = entries.Select(entry => new WatchedItemRequest(entry.Path, Earlier(DateOnly.FromDateTime(entry.AddedAt.UtcDateTime), today))).ToList();
        var items = await watchedItemsQuery.GetAsync(requests, options.Value.HistoryDays, cancellationToken);
        return Partial("_WatchedItems", viewBuilder.Build(items, entries));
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
        var requests = Clean(list.Entries).Select(entry => new WatchedItemRequest(entry.Path, lastVisit ?? today)).ToList();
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

        var entries = Clean(list.Entries);

        // A browser can know its old list and what it added since.
        var known = (list.Known ?? []).Where(WatchedAddress.IsValid).Take((options.Value.MaximumEntries + options.Value.MaximumOwnedItems) * 2).Select(path => path!).ToList();
        return await savedWatchlistService.MergeAsync(account, entries, known, list.KnownQuantities ?? new Dictionary<string, decimal>(), cancellationToken) is { } merged
            ? new JsonResult(new { version = 1, entries = merged })
            : NotFound();
    }

    /// <summary>The entries that can be on a list, as many as fit: the owned ones have a limit of their own.</summary>
    private List<SavedWatchlistEntry> Clean(IReadOnlyList<WatchlistRequestEntry> entries)
    {
        var valid = entries
            .Where(entry => WatchedAddress.IsValid(entry?.Path))
            .DistinctBy(entry => entry.Path, StringComparer.Ordinal)
            .Select(entry => new SavedWatchlistEntry(entry.Path!, entry.AddedAt, WholeNumber(entry.Quantity)))
            .ToLookup(entry => entry.Quantity is not null);
        return [.. valid[true].Take(options.Value.MaximumOwnedItems), .. valid[false].Take(options.Value.MaximumEntries)];
    }

    /// <summary>Null for a number that no visitor can have, such as none.</summary>
    private decimal? WholeNumber(decimal? quantity) =>
        quantity >= 1m && quantity <= options.Value.MaximumQuantity ? decimal.Floor(quantity.Value) : null;

    /// <summary>A clock that is ahead must not put an entry into the future.</summary>
    private static DateOnly Earlier(DateOnly first, DateOnly second) => first < second ? first : second;
}
