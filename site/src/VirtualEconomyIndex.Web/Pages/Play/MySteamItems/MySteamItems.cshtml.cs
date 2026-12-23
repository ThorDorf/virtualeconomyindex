using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.RateLimiting;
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
    MySteamItemsReader reader,
    MySteamItemsPrices prices,
    MySteamItemsPicture picture,
    IRateLimitGate rateLimitGate,
    IGameListQuery gameListQuery,
    IOptions<MySteamItemsOptions> options,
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

    /// <summary>Present when this request may take as long as Steam does.</summary>
    [BindProperty(SupportsGet = true, Name = "read")]
    public string? Step { get; set; }

    /// <summary>Present when the visitor wants the other games in the picture too.</summary>
    [BindProperty(SupportsGet = true, Name = "all")]
    public string? EveryGame { get; set; }

    public bool HasMoreGames => Read!.Games.Count < options.Value.GameSlugs.Count;

    public MySteamItemsRead? Read { get; private set; }

    /// <summary>What went wrong, as the key of its text; null when nothing did.</summary>
    public string? Problem { get; private set; }

    public string StepAddress => $"?result={Read!.Token}&read=1";

    public string Hue { get; private set; } = ItemTintColour.AttributeValue(DefaultHue);

    /// <summary>The games that are read, with their names.</summary>
    public IReadOnlyList<(string Slug, string Name)> Games { get; private set; } = [];

    public int Year => prices.Year;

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
            (Read.IsEveryGameWanted, Read.IsIncomplete, Read.State) = (true, false, MySteamItemsState.Reading);
            return SeeOther($"{MySteamItemsPaths.Page}?result={Read.Token}");
        }

        if (Read.State == MySteamItemsState.Reading)
        {
            if (Step is not null)
            {
                var gamesBefore = Read.Games.Count;
                await reader.StepAsync(Read, prices);
                if (Read.Games.Count > gamesBefore || Read.State != MySteamItemsState.Reading)
                {
                    return SeeOther($"{MySteamItemsPaths.Page}?result={Read.Token}");
                }
            }

            // The browser keeps this page on the screen while the next request reads the next game.
            var seconds = Step is null ? 0 : options.Value.BusyWaitSeconds;
            Response.Headers["Refresh"] = string.Create(CultureInfo.InvariantCulture, $"{seconds};url={StepAddress}");
            Games = [.. (await gameListQuery.GetAsync(cancellationToken)).Games
                .Where(game => options.Value.GameSlugs.Contains(game.Slug))
                .OrderBy(game => options.Value.GameSlugs.IndexOf(game.Slug))
                .Select(game => (game.Slug, game.Name))];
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
