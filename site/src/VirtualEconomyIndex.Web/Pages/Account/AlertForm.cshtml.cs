using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.Scene;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>
/// <c>/account/alerts/create/</c>: one item, one price on its graph or one move, one button. A visitor without an account fills in an address in the
/// same form, and the link in the email saves the alert. With <c>?alert=</c> it changes an alert of the signed-in user.
/// </summary>
[AccountPage(AllowsSignedOut = true, NeedsAlerts = true)]
public sealed class AlertFormModel(
    IAlertService alertService,
    SignInLinkSender linkSender,
    AccountSceneBuilder sceneBuilder,
    IDisplayFormatter formatter,
    AlertText alertText,
    IOptions<AlertsOptions> options,
    IOptions<FreePlanOptions> planOptions,
    IStringLocalizer<AlertFormModel> text) : AccountPageModel
{
    public const string AlertParameter = "alert";

    /// <summary>Prices from this amount are suggested without decimals.</summary>
    private const decimal WholeAmountFrom = 100m;
    private const decimal SeparatedFrom = 1_000_000m;

    private const int SmallPriceDecimals = 2;

    public AlertItem Item { get; private set; } = null!;

    public AlertDraft Draft { get; private set; } = new(null, null, null);

    /// <summary>The alert that is changed, or null for a new one.</summary>
    public long? AlertIdentifier { get; private set; }

    public string? Email { get; private set; }

    public bool AsksForEmail => !IsSignedIn;

    public string CurrentPrice => alertText.Price(Item);

    /// <summary>True for an alert on a move by a percentage, false for one at a price.</summary>
    public bool IsChange => Draft.Choice is { IsPercentage: true };

    /// <summary>Whether the alert that is changed is watching, so that it can be paused.</summary>
    public bool IsWatching { get; private set; }

    public AccountScene Scene { get; private set; } = null!;

    /// <summary>How the currency of the item is written around the price.</summary>
    public StageNumberFormat PriceFormat => WatchlistViewBuilder.FormatOf(formatter.FormatPrice(0m, Item.CurrencyCode));

    /// <summary>The first thing to correct above the button; the address says so itself, below its field.</summary>
    public string? FirstError => ModelState
        .Where(entry => entry.Key != SignInModel.EmailField)
        .SelectMany(entry => entry.Value!.Errors)
        .Select(error => error.ErrorMessage)
        .FirstOrDefault();

    public bool HasPriceError => ModelState.TryGetValue(AlertDraft.ThresholdParameter, out var entry) && entry.Errors.Count > 0;

    /// <summary>The same item with the other kind of alert: at a price, or on a big move.</summary>
    public string OtherKindPath => (IsChange ? new AlertDraft(Item.Path, null, null) : new AlertDraft(Item.Path, FirstChange.Key, MovePercentages[0])).ToPath();

    public IReadOnlyList<SelectListItem> Choices =>
        [.. AlertChoice.All.Where(choice => choice.IsPercentage).Select(choice => new SelectListItem(alertText.Choice(choice), choice.Key, choice.Key == Draft.ChoiceKey))];

    /// <summary>The sizes of a move; one that was saved with another size is offered as well.</summary>
    public IReadOnlyList<SelectListItem> Percentages => [.. MovePercentages
        .Union(Draft.TryReadThreshold(out var own) ? [own.ToString("0.####", CultureInfo.InvariantCulture)] : [])
        .Select(value => new SelectListItem(value + "%", value, value == Draft.Threshold))];

    /// <summary>Prices around the price now.</summary>
    public IReadOnlyList<AlertPriceSuggestion> SuggestedPrices => [.. options.Value.SuggestedPriceChangesPercent
        .Select(percent => (Percent: percent, Threshold: SuggestThreshold(Item.ReferencePrice, percent)))
        .Where(suggestion => suggestion.Threshold is not null)
        .DistinctBy(suggestion => suggestion.Threshold)
        .Select(suggestion => new AlertPriceSuggestion(
            formatter.FormatChangePercent(suggestion.Percent).Replace(".0", string.Empty, StringComparison.Ordinal),
            suggestion.Threshold!,
            (Draft with { ItemPath = Item.Path, ChoiceKey = AlertDraft.PriceValue, Threshold = suggestion.Threshold }).ToPath(),
            suggestion.Threshold == Draft.Threshold))];

    private static AlertChoice FirstChange => AlertChoice.All.First(choice => choice.IsPercentage);

    private IReadOnlyList<string> MovePercentages => [.. options.Value.SuggestedMovesPercent.Select(percent => percent.ToString(CultureInfo.InvariantCulture))];

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.AlertForm;

    public async Task<IActionResult> OnGetAsync([FromQuery(Name = AlertParameter)] long? alertIdentifier, CancellationToken cancellationToken)
    {
        if (alertIdentifier is { } identifier)
        {
            return await LoadAlertAsync(identifier, cancellationToken) ?? await ShowAsync(cancellationToken);
        }

        Draft = AlertDraft.Read(name => Request.Query[name]);
        if (await alertService.FindItemAsync(Draft.ItemPath, cancellationToken) is not { } item)
        {
            return new StatusCodeResult(StatusCodes.Status404NotFound);
        }

        Item = item;
        Draft = Draft.Towards(item);
        if (Draft.Threshold is null)
        {
            Draft = Draft with { ItemPath = item.Path, ChoiceKey = AlertChoice.All[0].Key, Threshold = SuggestThreshold(item.ReferencePrice, -options.Value.SuggestedPriceDropPercent) };
        }
        else if (await alertService.CheckAsync(Draft, cancellationToken) is not AlertSaveStatus.Saved and var refusal)
        {
            AddError(refusal);
        }
        else if (UserIdentifier is { } user && (await alertService.ListAsync(user, cancellationToken)).Count >= planOptions.Value.MaximumAlerts)
        {
            AddError(AlertSaveStatus.LimitReached);
        }

        return await ShowAsync(cancellationToken);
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
        Draft = Draft.Towards(item);
        return UserIdentifier is { } user
            ? await AnswerAsync(await alertService.CreateAsync(user, Draft, cancellationToken), cancellationToken)
            : await SendLinkAsync(cancellationToken);
    }

    /// <summary>A price in its field: "80", "80.50" or "0.0325".</summary>
    // From a million on the thousands are separated. Below it a single comma could be read as a decimal one.
    private static string Written(decimal price) => price.ToString(price != decimal.Truncate(price) ? "0.00##" : price >= SeparatedFrom ? "#,0" : "0", CultureInfo.InvariantCulture);

    private static string? SuggestThreshold(decimal? price, int changePercent)
    {
        if (price is not { } current)
        {
            return null;
        }

        var target = current * (100 + changePercent) / 100m;
        var rounded = Math.Round(target, target >= WholeAmountFrom ? 0 : SmallPriceDecimals, changePercent < 0 ? MidpointRounding.ToZero : MidpointRounding.AwayFromZero);
        if (rounded >= SeparatedFrom)
        {
            // Four digits say enough about a price of millions: 1,249,000,000.
            var step = 1m;
            while (rounded / step >= 10_000m)
            {
                step *= 10m;
            }

            rounded = decimal.Truncate(rounded / step) * step;
        }

        return rounded > 0m && rounded != current ? Written(rounded) : null;
    }

    private async Task<IActionResult> ShowAsync(CancellationToken cancellationToken)
    {
        decimal? target = !IsChange && Draft.TryReadThreshold(out var price) ? price : null;
        Scene = await sceneBuilder.ForItemAsync(Item, target ?? (IsChange ? null : Item.ReferencePrice), canSetPrice: !IsChange, cancellationToken);
        return Page();
    }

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
            return await ShowAsync(cancellationToken);
        }

        if (await linkSender.SendAsync(new SignInRequest(address, (Draft with { ItemPath = Item.Path }).ToPath(), ShowsAddress: true), HttpContext))
        {
            return SeeOther(AccountPaths.SignInSent);
        }

        ModelState.AddModelError(SignInModel.EmailField, text["TooManyLinks"].Value);
        Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return await ShowAsync(cancellationToken);
    }

    private async Task<IActionResult> SaveChangeAsync(long identifier, CancellationToken cancellationToken)
    {
        var draft = Draft;
        if (await LoadAlertAsync(identifier, cancellationToken) is { } refused)
        {
            return refused;
        }

        Draft = draft.Towards(Item);
        return await AnswerAsync(await alertService.UpdateAsync(UserIdentifier!.Value, identifier, Draft, cancellationToken), cancellationToken);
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
        IsWatching = entry.Alert is { IsEnabled: true, State: AlertState.Active or AlertState.CoolingDown };
        Item = item;
        Draft = new AlertDraft(
            item.Path,
            AlertChoice.Find(entry.Alert.ConditionType, entry.Alert.WindowKey)?.Key,
            entry.Alert.ThresholdValue is { } stored ? AlertRule.IsPercentage(entry.Alert.ConditionType) ? stored.ToString("0.####", CultureInfo.InvariantCulture) : Written(stored) : null,
            entry.Alert.PriceBasis == AlertPriceBasis.LowestAsk,
            entry.Alert.IsRepeating);
        return null;
    }

    private async Task<IActionResult> AnswerAsync(AlertSaveStatus status, CancellationToken cancellationToken)
    {
        switch (status)
        {
            case AlertSaveStatus.Saved:
                return SeeOther(AlertIdentifier is { } changed ? OverviewModel.SavedPathOf(changed) : OverviewModel.SavedPath);
            case AlertSaveStatus.ItemNotFound or AlertSaveStatus.AlertNotFound:
                return new StatusCodeResult(StatusCodes.Status404NotFound);
            case AlertSaveStatus.AccountNotFound:
                return SeeOther(AccountPaths.Settings);
            default:
                AddError(status);
                return await ShowAsync(cancellationToken);
        }
    }

    private void AddError(AlertSaveStatus status)
    {
        var (field, message) = status switch
        {
            AlertSaveStatus.ConditionInvalid => (AlertDraft.ChoiceParameter, text["ConditionInvalid"].Value),
            AlertSaveStatus.AlreadyReached => (AlertDraft.ThresholdParameter, Draft.PriceBasis == AlertPriceBasis.LowestAsk
                ? text["AlreadyReachedLowest"].Value
                : text["AlreadyReached", CurrentPrice].Value),
            AlertSaveStatus.LimitReached => (string.Empty, text["LimitReached", planOptions.Value.MaximumAlerts].Value),
            _ => (AlertDraft.ThresholdParameter, text[Draft.Choice is { IsPercentage: true } ? "PercentageInvalid" : "PriceInvalid"].Value),
        };
        ModelState.AddModelError(field, message);
    }
}
