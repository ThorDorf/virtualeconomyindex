using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Calculators.InventoryValue;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.InventoryValue;

/// <summary>
/// <c>/{gameSlug}/tools/inventory-value/</c>: what a public Steam inventory is worth (task TLS-016). A submitted profile is
/// answered with a redirect to a result address that holds only an unguessable token, so the profile stays in no address.
/// No answer of this page is kept in a shared cache.
/// </summary>
public sealed class InventoryValueModel(
    ToolPageContext context,
    IInventoryFetchRequestService requests,
    InventoryReader reader,
    DailySaltedAddressHasher addressHasher,
    IOptions<InventoryOptions> inventoryOptions,
    IOptions<InventoryValueOptions> options,
    IStringLocalizer<InventoryValueModel> text) : ToolPageModel(context)
{
    public const string Slug = "inventory-value";
    public const string ProfileField = "profile";

    private const string ResultField = "result";
    private const string ReadField = "read";

    public override string ToolSlug => Slug;

    [BindProperty(SupportsGet = true, Name = ProfileField)]
    public string? Profile { get; set; }

    /// <summary>The token of a result.</summary>
    [BindProperty(SupportsGet = true, Name = ResultField)]
    public string? Result { get; set; }

    /// <summary>Present when the waiting page has been shown and this request may take as long as Steam does.</summary>
    [BindProperty(SupportsGet = true, Name = ReadField)]
    public string? Read { get; set; }

    /// <summary>The state of the asked result; null on the page with the empty form.</summary>
    public InventoryImportStatus? State { get; private set; }

    public bool IsWaiting => State is InventoryImportStatus.Queued or InventoryImportStatus.Fetching;

    /// <summary>Another inventory is being read, so this one could not be started yet.</summary>
    public bool IsBusy => IsWaiting && Read is not null;

    /// <summary>The address that reads the inventory, for a browser that does not go on by itself.</summary>
    public string ReadAddress => $"?{ResultField}={Result}&{ReadField}=1";

    public DateTimeOffset? ReadAt { get; private set; }

    public InventoryValuation? Valuation { get; private set; }

    /// <summary>What is known about each line, by market name.</summary>
    public IReadOnlyDictionary<string, InventoryHoldingReadModel> Holdings { get; private set; } = new Dictionary<string, InventoryHoldingReadModel>();

    public int TopItemCount => options.Value.TopItemCount;

    public int MaximumTableRows => options.Value.MaximumTableRows;

    public int ResultHours => inventoryOptions.Value.AnonymousResultHours;

    public IReadOnlyList<BreadcrumbItem> Trail => [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        DescribePage();
        if (!string.IsNullOrEmpty(Result))
        {
            return await ShowResultAsync(Result, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(Profile))
        {
            var answer = await requests.RequestAsync(GameSlug, Profile, addressHasher.Hash(HttpContext.Connection.RemoteIpAddress), cancellationToken);
            if (answer.ResultToken is { } token)
            {
                return SeeOther(token);
            }

            KeepOutOfSearch();
            AddFieldError(
                ProfileField,
                answer.Status == InventoryFetchRequestStatus.VisitorLimitReached ? "VisitorLimitReached" : "ProfileInvalid",
                inventoryOptions.Value.MaximumProfilesPerVisitorPerHour);
        }

        return Page();
    }

    private async Task<IActionResult> ShowResultAsync(string token, CancellationToken cancellationToken)
    {
        KeepOutOfSearch();
        var result = await requests.GetAsync(token, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        if (Read is not null)
        {
            if (result.State == InventoryImportStatus.Queued)
            {
                await reader.ReadAsync(requests, GameSlug, token);
                result = await requests.GetAsync(token, cancellationToken) ?? result;
            }

            if (result.State != InventoryImportStatus.Queued)
            {
                return SeeOther(token);
            }
        }

        State = result.State;
        ReadAt = result.CompletedAtUtc is { } completed ? new DateTimeOffset(DateTime.SpecifyKind(completed, DateTimeKind.Utc)) : null;
        if (IsWaiting)
        {
            // The first view only says what is happening. The browser keeps it on screen while the next request reads the inventory.
            var seconds = Read is null ? 0 : options.Value.WaitingSeconds;
            Response.Headers["Refresh"] = string.Create(CultureInfo.InvariantCulture, $"{seconds};url={ReadAddress}");
        }
        else if (State == InventoryImportStatus.Done)
        {
            var holdings = await requests.ReadHoldingsAsync(GameSlug, result.Lines, cancellationToken);
            Holdings = holdings.ToDictionary(holding => holding.MarketHashName, StringComparer.Ordinal);
            Valuation = InventoryValueCalculator.Calculate(holdings.Where(holding => holding.Quantity > 0).Select(ToHolding).ToList());
        }

        return Page();
    }

    private InventoryHolding ToHolding(InventoryHoldingReadModel holding) => new(
        holding.MarketHashName,
        holding.MarketHashName,
        holding.CategoryName ?? text["OtherCategory"].Value,
        holding.Quantity,
        ToCents(holding.ReferencePrice),
        PriceBefore(holding.ReferencePrice, holding.ChangePercent24Hours),
        PriceBefore(holding.ReferencePrice, holding.ChangePercent7Days));

    private static long? ToCents(decimal? price) => price is { } amount ? CentRounding.RoundHalfUp(amount * 100m) : null;

    private static long? PriceBefore(decimal? price, decimal? changePercent) =>
        changePercent is { } change and > -100m ? ToCents(price / (1m + (change / 100m))) : null;

    /// <summary>303, so that neither the entered profile nor the reading step stays in the address bar.</summary>
    private StatusCodeResult SeeOther(string token)
    {
        Response.Headers.Location = $"/{GameSlug}/tools/{Slug}/?{ResultField}={token}";
        Response.Headers.CacheControl = "no-store";
        return new StatusCodeResult(StatusCodes.Status303SeeOther);
    }

    private void KeepOutOfSearch()
    {
        Metadata.IndexState = IndexState.NoIndex;
        Metadata.RobotsDirectiveOverride = "noindex, nofollow";
    }
}
