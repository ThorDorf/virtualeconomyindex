using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>
/// <c>/my-steam-items/</c>: a player enters a Steam profile and gets one picture of what they own and what the year did to it.
/// The profile is posted, so it stays in no address and no server log; the result has an address nobody can guess and is gone after an hour.
/// </summary>
[IgnoreAntiforgeryToken]
public sealed class MySteamItemsModel(
    MySteamItemsStore store,
    MySteamItemsLine line,
    MySteamItemsPrices prices,
    MySteamItemsPicture picture,
    IRateLimitGate rateLimitGate,
    IOptions<MySteamItemsOptions> options,
    IOptions<WatchlistOptions> watchlistOptions,
    IConfiguration configuration,
    IStringLocalizer<MySteamItemsModel> text) : PublicPageModel
{
    public const string ProfileField = "profile";
    public const string PageType = "Play";

    /// <summary>A violet, the ground of the page while there is no item to take a colour from.</summary>
    private const int DefaultHue = 9;

    [BindProperty(Name = ProfileField)]
    public string? Profile { get; set; }

    /// <summary>The token of a result.</summary>
    [BindProperty(SupportsGet = true, Name = "result")]
    public string? Result { get; set; }

    /// <summary>Present when the visitor wants the other games in the picture too.</summary>
    [BindProperty(SupportsGet = true, Name = "all")]
    public string? EveryGame { get; set; }

    public bool HasMoreGames => Read!.Games.Count < options.Value.GameSlugs.Count;

    public MySteamItemsRead? Read { get; private set; }

    /// <summary>What went wrong, as the key of its text; null when nothing did.</summary>
    public string? Problem { get; private set; }

    /// <summary>The place in the line, 1 for the next.</summary>
    public int Place { get; private set; }

    /// <summary>About how long it still takes.</summary>
    public int Seconds { get; private set; }

    public int AskSeconds => options.Value.AskSeconds;

    public int GameFromSeconds => options.Value.GameFromSeconds;

    public string Hue { get; private set; } = ItemTintColour.AttributeValue(DefaultHue);

    public int Year => prices.Year;

    /// <summary>What "Keep these items" puts on the watchlist: the address and the number of each, the most valuable first.</summary>
    public string KeptItems => JsonSerializer.Serialize(Read!.Summary!.Items
        .Where(item => WatchedAddress.IsValid(item.WatchPath))
        .GroupBy(item => item.WatchPath!, item => item.Quantity)
        .Take(watchlistOptions.Value.MaximumOwnedItems)
        .Select(group => new object[] { group.Key, group.Sum() }));

    public int MaximumListedItems => options.Value.MaximumListedItems;

    public int MinimumComparedPercent => options.Value.MinimumComparedPercent;

    public IStringLocalizer<MySteamItemsModel> Text => text;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!IsEnabled)
        {
            return NotFound();
        }

        Describe();
        if (string.IsNullOrEmpty(Result))
        {
            return Page();
        }

        Metadata.IndexState = IndexState.NoIndex;
        Metadata.RobotsDirectiveOverride = "noindex, nofollow";
        Response.Headers.CacheControl = "no-store";
        Read = store.Find(Result);
        if (Read is null)
        {
            Problem = "Expired";
            return Page();
        }

        if (EveryGame is not null && Read.State == MySteamItemsState.Done && HasMoreGames)
        {
            (Read.IsEveryGameWanted, Read.IsIncomplete, Read.Refusals, Read.State) = (true, false, 0, MySteamItemsState.Reading);
            return SeeOther($"{MySteamItemsPaths.Page}?result={Read.Token}");
        }

        if (Read.State == MySteamItemsState.Reading)
        {
            (Place, Seconds) = line.GetPlace(Read);
            return Page();
        }

        if (Read.State != MySteamItemsState.Done)
        {
            Problem = Read.State.ToString();
        }
        else if (Read.Summary!.Items.Count == 0)
        {
            Problem = "NothingPriced";
        }
        else
        {
            Hue = ItemTintColour.AttributeValue(picture.HueOf(Read.Summary));
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!IsEnabled)
        {
            return NotFound();
        }

        Describe();
        Response.Headers.CacheControl = "no-store";
        if (SteamProfileReference.Parse(Profile) is not { } profile)
        {
            Problem = "ProfileInvalid";
            return Page();
        }

        if (store.Find(profile) is { } recent)
        {
            return SeeOther($"{MySteamItemsPaths.Page}?result={recent.Token}");
        }

        var address = HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        if (!await rateLimitGate.TryAcquireAsync(RateLimitingPolicyNames.InventoryLookup, address, cancellationToken))
        {
            Problem = "VisitorLimitReached";
            return Page();
        }

        if (line.IsFull)
        {
            Problem = "LineFull";
            return Page();
        }

        return SeeOther($"{MySteamItemsPaths.Page}?result={store.Add(profile).Token}");
    }

    private bool IsEnabled => configuration.GetValue<bool>(MySteamItemsOptions.EnabledKey);

    /// <summary>303, so that a reload never posts or reads again.</summary>
    private StatusCodeResult SeeOther(string address)
    {
        Response.Headers.Location = address;
        Response.Headers.CacheControl = "no-store";
        return new StatusCodeResult(StatusCodes.Status303SeeOther);
    }

    private void Describe()
    {
        this.SetPageType(PageType);
        Metadata.Title = text["PageTitle", Year].Value;
        Metadata.Description = text["PageDescription"].Value;
        Metadata.CanonicalPath = MySteamItemsPaths.Page;
        Metadata.IndexState = options.Value.IsListed ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.OpenGraph.ImagePath = MySteamItemsPaths.ExamplePicture;
        Metadata.OpenGraph.ImageAlternativeText = text["ExampleAlternative"].Value;
        Metadata.Breadcrumb = [new BreadcrumbEntry(text["Home"].Value, "/"), new BreadcrumbEntry(text["Heading"].Value, null)];
    }
}
