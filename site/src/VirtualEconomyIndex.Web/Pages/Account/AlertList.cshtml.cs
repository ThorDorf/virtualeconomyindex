using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Components.Badge;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary><c>/account/alerts/</c>: every alert with its item, its state and what can be done with it.</summary>
[AccountPage(NeedsAlerts = true)]
public sealed class AlertListModel(
    IAlertService alertService,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    AlertText alertText,
    IStringLocalizer<AlertListModel> text) : AccountPageModel
{
    public const string SavedPath = AccountPaths.Alerts + "?saved=true";

    public const string AlertField = "alert";
    public const string ActionField = "action";
    public const string PauseAction = "pause";
    public const string ResumeAction = "resume";
    public const string DeleteAction = "delete";
    public const string RestartEmailAction = "restart-email";

    public IReadOnlyList<AlertListEntry> Entries { get; private set; } = [];

    public bool IsJustSaved { get; private set; }

    public bool IsEmailStopped { get; private set; }

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.Alerts;

    public async Task OnGetAsync([FromQuery(Name = "saved")] bool isSaved, CancellationToken cancellationToken)
    {
        var user = UserIdentifier!.Value;
        IsJustSaved = isSaved;
        IsEmailStopped = await alertService.IsEmailStoppedAsync(user, cancellationToken);
        Entries = await alertService.ListAsync(user, cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(
        [FromForm(Name = ActionField)] string? action,
        [FromForm(Name = AlertField)] long alertIdentifier,
        CancellationToken cancellationToken)
    {
        var user = UserIdentifier!.Value;
        switch (action)
        {
            case PauseAction:
                await alertService.PauseAsync(user, alertIdentifier, cancellationToken);
                break;
            case ResumeAction:
                await alertService.ResumeAsync(user, alertIdentifier, cancellationToken);
                break;
            case DeleteAction:
                await alertService.DeleteAsync(user, alertIdentifier, cancellationToken);
                break;
            case RestartEmailAction:
                await alertService.RestartEmailAsync(user, cancellationToken);
                break;
            default:
                return BadRequest();
        }

        return SeeOther(AccountPaths.Alerts);
    }

    public string Condition(AlertListEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return alertText.Condition(entry.Alert, entry.Item);
    }

    public string Name(AlertListEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Item?.DisplayName ?? text["ItemGone"].Value;
    }

    public int? Tint(AlertListEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Item is { } item ? pictureColour.GetHueStep(item.ImageSourceUrl, item.GameSlug) : null;
    }

    /// <summary>The quiet line: the price now, and when the alert last sent an email.</summary>
    public string Detail(AlertListEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var parts = new List<string>();
        if (entry.Item is { ReferencePrice: not null } item)
        {
            parts.Add(text["Now", alertText.Price(item)].Value);
        }

        if (entry.Alert.LastTriggeredAtUtc is { } triggeredAtUtc)
        {
            parts.Add(text["LastEmail", formatter.FormatDate(new DateTimeOffset(DateTime.SpecifyKind(triggeredAtUtc, DateTimeKind.Utc)))].Value);
        }

        return string.Join(text["Separator"].Value, parts);
    }

    public string StateText(Alert alert)
    {
        ArgumentNullException.ThrowIfNull(alert);
        return text["State." + (alert.State == AlertState.CoolingDown ? AlertState.Active : alert.State)].Value;
    }

    public static BadgeVariant StateVariant(Alert alert)
    {
        ArgumentNullException.ThrowIfNull(alert);
        return alert.State switch
        {
            AlertState.Active or AlertState.CoolingDown => BadgeVariant.Gain,
            AlertState.Triggered => BadgeVariant.Accent,
            AlertState.ChannelFailed => BadgeVariant.Warning,
            _ => BadgeVariant.Neutral,
        };
    }

    public static bool IsWatching(Alert alert)
    {
        ArgumentNullException.ThrowIfNull(alert);
        return alert is { IsEnabled: true, State: AlertState.Active or AlertState.CoolingDown };
    }
}
