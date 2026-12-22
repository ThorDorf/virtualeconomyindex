using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.RateLimiting;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>
/// <c>/account/alerts/create/</c>: one item, one condition, one button. A visitor without an account fills in an address in the
/// same form, and the link in the email saves the alert. With <c>?alert=</c> it changes an alert of the signed-in user.
/// </summary>
[AccountPage(AllowsSignedOut = true, NeedsAlerts = true)]
public sealed class AlertFormModel(
    IAlertService alertService,
    IMagicLinkService magicLinkService,
    IRateLimitGate rateLimitGate,
    IItemPictureColour pictureColour,
    AlertText alertText,
    IOptions<AlertsOptions> options,
    IOptions<FreePlanOptions> planOptions,
    IStringLocalizer<AlertFormModel> text) : AccountPageModel
{
    public const string AlertParameter = "alert";

    /// <summary>Prices from this amount are suggested without decimals.</summary>
    private const decimal WholeAmountFrom = 100m;

    private const int SmallPriceDecimals = 2;

    public AlertItem Item { get; private set; } = null!;

    public AlertDraft Draft { get; private set; } = new(null, null, null);

    /// <summary>The alert that is changed, or null for a new one.</summary>
    public long? AlertIdentifier { get; private set; }

    public string? Email { get; private set; }

    public bool AsksForEmail => !IsSignedIn;

    public string CurrentPrice => alertText.Price(Item);

    public int? Tint => pictureColour.GetHueStep(Item.ImageSourceUrl, Item.GameSlug);

    public IReadOnlyList<SelectListItem> Choices => [.. AlertChoice.All.Select(choice => new SelectListItem(alertText.Choice(choice), choice.Key))];

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.AlertForm;

    public async Task<IActionResult> OnGetAsync([FromQuery(Name = AlertParameter)] long? alertIdentifier, CancellationToken cancellationToken)
    {
        if (alertIdentifier is { } identifier)
        {
            return await LoadAlertAsync(identifier, cancellationToken) ?? Page();
        }

        Draft = AlertDraft.Read(name => Request.Query[name]);
        if (await alertService.FindItemAsync(Draft.ItemPath, cancellationToken) is not { } item)
        {
            return new StatusCodeResult(StatusCodes.Status404NotFound);
        }

        Item = item;
        if (Draft.Threshold is null)
        {
            Draft = Draft with { ItemPath = item.Path, ChoiceKey = AlertChoice.All[0].Key, Threshold = SuggestThreshold(item.ReferencePrice) };
        }
        else if (await alertService.CheckAsync(Draft, cancellationToken) is not AlertSaveStatus.Saved and var refusal)
        {
            AddError(refusal);
        }
        else if (UserIdentifier is { } user && (await alertService.ListAsync(user, cancellationToken)).Count >= planOptions.Value.MaximumAlerts)
        {
            AddError(AlertSaveStatus.LimitReached);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(
        [FromForm(Name = AlertParameter)] long? alertIdentifier,
        [FromForm(Name = SignInModel.EmailField)] string? email,
        CancellationToken cancellationToken)
    {
        Draft = AlertDraft.Read(name => Request.Form[name]);
        Email = email;
        if (alertIdentifier is { } identifier)
        {
            return await SaveChangeAsync(identifier, cancellationToken);
        }

        if (await alertService.FindItemAsync(Draft.ItemPath, cancellationToken) is not { } item)
        {
            return new StatusCodeResult(StatusCodes.Status404NotFound);
        }

        Item = item;
        return UserIdentifier is { } user
            ? Answer(await alertService.CreateAsync(user, Draft, cancellationToken))
            : await SendLinkAsync(cancellationToken);
    }

    private static string? SuggestThreshold(decimal? price, int dropPercent)
    {
        if (price is not { } current)
        {
            return null;
        }

        var target = current * (100 - dropPercent) / 100m;
        var rounded = Math.Round(target, target >= WholeAmountFrom ? 0 : SmallPriceDecimals, MidpointRounding.ToZero);
        return (rounded > 0m && rounded < current ? rounded : null as decimal?)?.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private string? SuggestThreshold(decimal? price) => SuggestThreshold(price, options.Value.SuggestedPriceDropPercent);

    private async Task<IActionResult> SendLinkAsync(CancellationToken cancellationToken)
    {
        if (await alertService.CheckAsync(Draft, cancellationToken) is not AlertSaveStatus.Saved and var refusal)
        {
            AddError(refusal);
        }

        if (!EmailAddressText.TryRead(Email, out var address))
        {
            ModelState.AddModelError(SignInModel.EmailField, text["EmailInvalid"].Value);
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!await rateLimitGate.TryAcquireAsync(RateLimitingPolicyNames.SignIn, RateLimitPartitionKeys.ForAddress(HttpContext), cancellationToken))
        {
            return AccountPageAttribute.TooManyRequests(HttpContext, RateLimitingPolicyNames.SignIn);
        }

        await magicLinkService.RequestAsync(address, (Draft with { ItemPath = Item.Path }).ToPath(), alertText.Summary(Draft, Item), HttpContext);
        return SeeOther(AccountPaths.SignInSent);
    }

    private async Task<IActionResult> SaveChangeAsync(long identifier, CancellationToken cancellationToken)
    {
        var draft = Draft;
        if (await LoadAlertAsync(identifier, cancellationToken) is { } refused)
        {
            return refused;
        }

        Draft = draft;
        return Answer(await alertService.UpdateAsync(UserIdentifier!.Value, identifier, draft, cancellationToken));
    }

    /// <summary>Fills the page from a stored alert. The result is null when that worked.</summary>
    private async Task<IActionResult?> LoadAlertAsync(long identifier, CancellationToken cancellationToken)
    {
        if (UserIdentifier is not { } user)
        {
            return SeeOther(AccountPaths.SignInWithReturn(AccountPaths.Alerts));
        }

        var entry = (await alertService.ListAsync(user, cancellationToken)).FirstOrDefault(candidate => candidate.Alert.Identifier == identifier);
        if (entry?.Item is not { } item)
        {
            return new StatusCodeResult(StatusCodes.Status404NotFound);
        }

        AlertIdentifier = identifier;
        Item = item;
        Draft = new AlertDraft(
            item.Path,
            AlertChoice.Find(entry.Alert.ConditionType, entry.Alert.WindowKey)?.Key,
            entry.Alert.ThresholdValue?.ToString("0.####", CultureInfo.InvariantCulture),
            entry.Alert.PriceBasis == AlertPriceBasis.LowestAsk,
            entry.Alert.IsRepeating);
        return null;
    }

    private IActionResult Answer(AlertSaveStatus status)
    {
        switch (status)
        {
            case AlertSaveStatus.Saved:
                return SeeOther(AlertListModel.SavedPath);
            case AlertSaveStatus.ItemNotFound or AlertSaveStatus.AlertNotFound:
                return new StatusCodeResult(StatusCodes.Status404NotFound);
            case AlertSaveStatus.AccountNotFound:
                return SeeOther(AccountPaths.Settings);
            default:
                AddError(status);
                return Page();
        }
    }

    private void AddError(AlertSaveStatus status)
    {
        var (field, message) = status switch
        {
            AlertSaveStatus.ConditionInvalid => (AlertDraft.ChoiceParameter, text["ConditionInvalid"].Value),
            AlertSaveStatus.AlreadyReached => (AlertDraft.ThresholdParameter, Draft.PriceBasis == AlertPriceBasis.LowestAsk
                ? text["AlreadyReachedLowest"].Value
                : text[Draft.Choice?.ConditionType == AlertConditionType.PriceAbove ? "AlreadyAbove" : "AlreadyBelow", CurrentPrice].Value),
            AlertSaveStatus.LimitReached => (string.Empty, text["LimitReached", planOptions.Value.MaximumAlerts].Value),
            _ => (AlertDraft.ThresholdParameter, text[Draft.Choice is { IsPercentage: true } ? "PercentageInvalid" : "PriceInvalid"].Value),
        };
        ModelState.AddModelError(field, message);
    }
}
