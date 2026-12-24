using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.SteamInventory;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>
/// <c>/my-steam-items/</c>: a player enters a Steam profile and gets one picture of what they own and the cash it brings.
/// The profile is posted, so it stays in no address and no server log; the result has an address nobody can guess and is gone after an hour.
/// Who does not want to wait for Steam brings the text of the own inventory along.
/// </summary>
[IgnoreAntiforgeryToken]
[RequestFormLimits(ValueLengthLimit = MaximumTextLength, KeyLengthLimit = 1024)]
[RequestSizeLimit(2 * MaximumTextLength)]
public sealed partial class MySteamItemsModel(
    MySteamItemsStore store,
    MySteamItemsLine line,
    MySteamItemsPrices prices,
    MySteamItemsPicture picture,
    MySteamItemsReader reader,
    MySteamItemsCardCode code,
    SteamInventoryText inventoryText,
    IRateLimitGate rateLimitGate,
    IOptions<MySteamItemsOptions> options,
    IOptions<WatchlistOptions> watchlistOptions,
    IConfiguration configuration,
    IStringLocalizer<MySteamItemsModel> text) : PublicPageModel
{
    public const string ProfileField = "profile";
    public const string TextField = "text";
    public const string PageType = "Play";

    /// <summary>The text of 2,000 pieces, the most Steam puts on one page, is up to about 5 million characters.</summary>
    private const int MaximumTextLength = 8 * 1024 * 1024;

    /// <summary>A violet, the ground of the page while there is no item to take a colour from.</summary>
    private const int DefaultHue = 9;

    [BindProperty(Name = ProfileField)]
    public string? Profile { get; set; }

    /// <summary>The token of a result.</summary>
    [BindProperty(SupportsGet = true, Name = "result")]
    public string? Result { get; set; }

    /// <summary>Present when the visitor wants to bring the items along.</summary>
    [BindProperty(SupportsGet = true, Name = "own")]
    public string? Own { get; set; }

    [BindProperty(Name = TextField)]
    public string? InventoryText { get; set; }

    public bool IsBringing { get; private set; }

    /// <summary>The picture as an address; null while there is no result.</summary>
    public string? CardCode { get; private set; }

    /// <summary>What each marketplace in the sum takes, such as "CSFloat 2%".</summary>
    public string Fees => string.Join(", ", prices.GetCashFees()
        .Select(fee => (Name: configuration[$"Marketplaces:{fee.ConnectorName}:Name"] ?? fee.ConnectorName, Percent: fee.HighestSellerFeePercent!.Value))
        .Where(fee => Read!.Summary!.Items.Any(item => item.Marketplace == fee.Name))
        .OrderBy(fee => fee.Percent)
        .Select(fee => string.Create(CultureInfo.InvariantCulture, $"{fee.Name} {fee.Percent:0.##}%")));

    /// <summary>The games that are not in the picture yet: all of a player who brings the items, none of one who was read whole.</summary>
    public IReadOnlyList<string> MissingGames => Read is null
        ? []
        : [.. (Read.GameSlugs ?? [.. options.Value.GameSlugs]).Except(Read.Games.Select(game => game.GameSlug))];

    public int OwnItemsFromSeconds => options.Value.OwnItemsFromSeconds;

    /// <summary>Where the 17 digits of a profile with a name of its own stand; without them there is no address of the inventory.</summary>
    public string NumberAddress => $"https://steamcommunity.com/id/{Read!.Profile!.ProfileName}?xml=1";

    /// <summary>Where the player sees the own inventory as text.</summary>
    public string AddressOf(string gameSlug) => inventoryText.Address(Read!.SteamIdentifier!, gameSlug);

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

        if (Own is not null && MissingGames.Count > 0)
        {
            IsBringing = true;
            return Page();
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
        else if (Read.Summary!.Cash <= 0m)
        {
            Problem = Read.GameSlugs is { Count: 0 } ? "NoItems" : "NothingPriced";
        }
        else
        {
            var card = MySteamItemsCard.Create(prices.Today, Read.Summary, options.Value);
            CardCode = code.Write(card);
            Hue = ItemTintColour.AttributeValue(picture.HueOf(Read.Summary.Items.Take(options.Value.MaximumPictures).Select(item => item.ImageKey)));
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
        if (InventoryText is not null)
        {
            return await AddOwnAsync(cancellationToken);
        }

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
            // The visitor can still bring the items along.
            Problem = "LineFull";
            Read = store.Add(profile, MySteamItemsState.LineFull);
            return Page();
        }

        return SeeOther($"{MySteamItemsPaths.Page}?result={store.Add(profile).Token}");
    }

    /// <summary>Adds the game in the text to what the visitor brought before, as a result of its own: the line may be reading the old one.</summary>
    private async Task<IActionResult> AddOwnAsync(CancellationToken cancellationToken)
    {
        Metadata.IndexState = IndexState.NoIndex;
        Read = store.Find(Result);
        if (Read is null)
        {
            Problem = "Expired";
            return Page();
        }

        IsBringing = true;
        var address = HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        if (!await rateLimitGate.TryAcquireAsync(RateLimitingPolicyNames.InventoryText, address, cancellationToken))
        {
            Problem = "VisitorLimitReached";
            return Page();
        }

        if (Read.SteamIdentifier is null)
        {
            if (NumberPattern().Match(InventoryText!) is not { Success: true } number)
            {
                Problem = "TextInvalid";
                return Page();
            }

            Read.SteamIdentifier = number.Value;
            return SeeOther($"{MySteamItemsPaths.Page}?result={Read.Token}&own=1");
        }

        if (inventoryText.Read(InventoryText) is not { } brought)
        {
            Problem = "TextInvalid";
            return Page();
        }

        var items = await prices.GetAsync(brought.GameSlug, [.. brought.Lines.Select(line => (line.MarketHashName, line.Quantity))], cancellationToken);
        var added = store.Add(null, MySteamItemsState.Done);
        added.SteamIdentifier = Read.SteamIdentifier;
        added.GameSlugs = Read.GameSlugs;
        added.IsIncomplete = !brought.IsWhole || (Read.Profile is null && Read.IsIncomplete);
        added.Games = [.. Read.Games.Where(game => game.GameSlug != brought.GameSlug), new MySteamItemsGameRead(brought.GameSlug, items)];
        reader.Finish(added);
        return SeeOther($"{MySteamItemsPaths.Page}?result={added.Token}");
    }

    [GeneratedRegex("7656[0-9]{13}", RegexOptions.CultureInvariant)]
    private static partial Regex NumberPattern();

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
        Metadata.OpenGraph.ImagePath = MySteamItemsPaths.ExampleLinkPicture;
        Metadata.OpenGraph.ImageAlternativeText = text["ExampleAlternative"].Value;
        Metadata.Breadcrumb = [new BreadcrumbEntry(text["Home"].Value, "/"), new BreadcrumbEntry(text["Heading"].Value, null)];
    }
}
