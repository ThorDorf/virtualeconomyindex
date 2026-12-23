using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Components.Badge;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;
using VirtualEconomyIndex.Web.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary><c>/account/alerts/</c>: every alert with its item, its state and what can be done with it.</summary>
[AccountPage(NeedsAlerts = true)]
public sealed class AlertListModel(
    IAlertService alertService,
    IItemPictureColour pictureColour,
    AlertGraphReader graphReader,
    IHomePageQuery homePageQuery,
    IOptions<WatchlistOptions> watchlistOptions,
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

    /// <summary>The graph of each alert by its identifier.</summary>
    public IReadOnlyDictionary<long, AlertGraph> Graphs { get; private set; } = new Dictionary<long, AlertGraph>();

    /// <summary>Items for the first alert, each with the address of the form.</summary>
    public IReadOnlyList<ItemGridEntry> Suggestions { get; private set; } = [];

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
        if (Entries.Count == 0)
        {
            await SuggestAsync(cancellationToken);
            return;
        }

        var closes = await graphReader.ReadAsync(Entries.Select(entry => entry.Item).OfType<AlertItem>(), cancellationToken);
        Graphs = Entries
            .Where(entry => entry.Item is not null)
            .Select(entry => (entry.Alert.Identifier, Graph: AlertGraph.Build(
                closes.GetValueOrDefault(entry.Item!.VariantIdentifier) ?? [],
                entry.Item.ReferencePrice,
                AlertRule.IsPercentage(entry.Alert.ConditionType) ? null : entry.Alert.ThresholdValue)))
            .Where(entry => entry.Graph is not null)
            .ToDictionary(entry => entry.Identifier, entry => entry.Graph!);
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

    private async Task SuggestAsync(CancellationToken cancellationToken)
    {
        var overview = await homePageQuery.GetAsync(cancellationToken);
        Suggestions = overview.TopItems
            .Take(watchlistOptions.Value.SuggestionCount)
            .Select(item => new ItemGridEntry(
                item.ItemName,
                new AlertDraft(HomeModel.ItemPath(item.GameSlug, item.ItemSlug), null, null).ToPath(),
                item.ImageSourceUrl,
                item.ReferencePrice.Amount))
            .ToList();
    }
}
