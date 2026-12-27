using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;
using VirtualEconomyIndex.Web.Features.Accounts.Scene;
using VirtualEconomyIndex.Web.Features.Accounts.Visits;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;
using VirtualEconomyIndex.Web.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>
/// <c>/account/</c>: what moved most among the items of the account since the last visit, its alerts and its watchlist. A new
/// account sees items to begin with. Right after an alert was saved, the page opens with that alert.
/// </summary>
public sealed class OverviewModel(
    IAlertService alertService,
    ISavedWatchlistService savedWatchlistService,
    IWatchedItemsQuery watchedItemsQuery,
    IHomePageQuery homePageQuery,
    AccountVisitService visitService,
    WatchlistViewBuilder watchlistViewBuilder,
    AlertText alertText,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    IOptions<AlertsOptions> alertsOptions,
    IOptions<WatchlistOptions> watchlistOptions,
    IConfiguration configuration,
    TimeProvider timeProvider,
    IStringLocalizer<OverviewModel> text) : AccountPageModel
{
    /// <summary>Where a new alert leads: this page, opened by the newest alert.</summary>
    public const string SavedPath = AccountPaths.Overview + "?" + SavedParameter + "=" + NewestValue;

    private const string SavedParameter = "saved";
    private const string NewestValue = "newest";

    /// <summary>Below this many items the page offers more.</summary>
    private const int FewItems = 4;

    /// <summary>A smaller move is not worth the top of the page.</summary>
    private const decimal SmallestNewsPercent = 0.5m;

    private const int DaysOfAWeek = 7;

    public string Account => UserIdentifier!.Value.ToString(CultureInfo.InvariantCulture);

    /// <summary>The saved watchlist as this page shows it. When the browser brings something new, the page loads once more.</summary>
    public string SavedPaths { get; private set; } = string.Empty;

    public AccountNews? News { get; private set; }

    public IReadOnlyList<AccountAlert> Alerts { get; private set; } = [];

    public IReadOnlyList<ItemGridEntry> Watched { get; private set; } = [];

    /// <summary>What the owned items are worth, one amount for each currency; empty when nothing is owned.</summary>
    public IReadOnlyList<string> OwnedTotals { get; private set; } = [];

    /// <summary>Items to begin with. Each opens the form for its alert, and its star puts it on the watchlist.</summary>
    public IReadOnlyList<ItemGridEntry> Suggestions { get; private set; } = [];

    /// <summary>The time that the changes on the page cover, read out to screen readers.</summary>
    public string Window { get; private set; } = string.Empty;

    public bool IsEmailStopped { get; private set; }

    public bool IsEmpty => News is null && Alerts.Count == 0 && Watched.Count == 0;

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.Overview;

    private bool HasAlerts => configuration.GetValue<bool>(AlertsOptions.FeatureKey);

    /// <summary>Where a changed alert leads.</summary>
    public static string SavedPathOf(long alertIdentifier) =>
        AccountPaths.Overview + QueryString.Create(SavedParameter, alertIdentifier.ToString(CultureInfo.InvariantCulture));

    public async Task OnGetAsync([FromQuery(Name = SavedParameter)] string? saved, CancellationToken cancellationToken)
    {
        var user = UserIdentifier!.Value;
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var lastVisit = await visitService.NoteAsync(user, cancellationToken);
        var alerts = HasAlerts ? await alertService.ListAsync(user, cancellationToken) : [];
        var watchlist = await savedWatchlistService.ListAsync(user, cancellationToken);
        IsEmailStopped = HasAlerts && await alertService.IsEmailStoppedAsync(user, cancellationToken);
        SavedPaths = string.Join(' ', watchlist.Select(entry => entry.Path).Order(StringComparer.Ordinal));

        // The change since the last visit comes from the daily close of that day.
        var requests = alerts.Select(entry => entry.Item?.Path).OfType<string>()
            .Concat(watchlist.Select(entry => entry.Path))
            .Distinct(StringComparer.Ordinal)
            .Select(path => new WatchedItemRequest(path, lastVisit ?? today))
            .ToList();
        var items = requests.Count == 0 ? [] : await watchedItemsQuery.GetAsync(requests, alertsOptions.Value.GraphDays, cancellationToken);
        var itemsByPath = items.ToDictionary(item => item.Path, StringComparer.Ordinal);

        Alerts = alerts.Select(entry => BuildAlert(entry, itemsByPath)).OrderByDescending(alert => alert.IsWatching).ToList();
        Watched = watchlist
            .Select(entry => itemsByPath.GetValueOrDefault(entry.Path))
            .OfType<WatchedItemReadModel>()
            .DistinctBy(item => (item.PagePath, item.VariantIdentifier))
            .OrderByDescending(item => Math.Abs(ChangeOf(item, lastVisit) ?? 0m))
            .Take(watchlistOptions.Value.AccountItemCount)
            .Select(item => new ItemGridEntry(
                item.ItemName,
                PageUrl(item),
                item.ImageSourceUrl,
                item.Price,
                ChangeOf(item, lastVisit),
                Note: item.VersionLabel,
                WatchPath: item.Path,
                CurrencyCode: item.CurrencyCode))
            .ToList();
        OwnedTotals = watchlistViewBuilder.BuildTotalTexts(items, watchlist);
        Window = text[lastVisit is null ? "WindowDay" : "WindowSince"].Value;
        News = FindSaved(saved) ?? FindMove(items, lastVisit, today);
        if (News is { IsSaved: true } && Alerts.Count == 1)
        {
            // The only alert already opens the page.
            Alerts = [];
        }

        if (HasAlerts && Alerts.Count + Watched.Count < FewItems)
        {
            await SuggestAsync(requests.Select(request => request.Path).ToHashSet(StringComparer.Ordinal), cancellationToken);
        }
    }

    private static decimal? ChangeOf(WatchedItemReadModel item, DateOnly? lastVisit) =>
        !item.IsPriceCurrent ? null : lastVisit is null ? item.ChangePercent24Hours : item.ChangePercentSinceAdded;

    /// <summary>A version opens on the page of its item, which is always served (decision URL-2).</summary>
    private static string PageUrl(WatchedItemReadModel item) =>
        item.VersionSlug is null ? item.PagePath : item.PagePath + "?variant=" + item.VersionSlug;

    private static string LowerFirst(string value) => value.Length == 0 ? value : char.ToLowerInvariant(value[0]) + value[1..];

    private AccountNews? FindSaved(string? saved)
    {
        var alert = saved == NewestValue
            ? Alerts.MaxBy(candidate => candidate.Identifier)
            : long.TryParse(saved, NumberStyles.None, CultureInfo.InvariantCulture, out var identifier) ? Alerts.FirstOrDefault(candidate => candidate.Identifier == identifier) : null;
        return alert is { Scene: { } scene, IsWatching: true }
            ? new AccountNews(scene, text["SavedHeading"].Value, text[alert.IsAboutLowestAsk ? "SavedLeadLowest" : "SavedLead", LowerFirst(alert.Condition)].Value, IsSaved: true)
            : null;
    }

    private AccountNews? FindMove(IReadOnlyList<WatchedItemReadModel> items, DateOnly? lastVisit, DateOnly today)
    {
        var item = items.MaxBy(candidate => Math.Abs(ChangeOf(candidate, lastVisit) ?? 0m));
        if (item is null || ChangeOf(item, lastVisit) is not { } change || Math.Abs(change) < SmallestNewsPercent)
        {
            return null;
        }

        var heading = text[change > 0m ? "Up" : "Down", formatter.FormatChangePercent(Math.Abs(change)).TrimStart('+')].Value;
        return new AccountNews(BuildScene(item, null), heading, Since(lastVisit, today), IsSaved: false);
    }

    private string Since(DateOnly? lastVisit, DateOnly today)
    {
        if (lastVisit is not { } day)
        {
            return text["InDay"].Value;
        }

        var days = today.DayNumber - day.DayNumber;
        var moment = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        return days == 1
            ? text["Yesterday"].Value
            : text["SinceDay", days < DaysOfAWeek ? day.ToString("dddd", CultureInfo.GetCultureInfo("en-US")) : formatter.FormatAxisDate(moment)].Value;
    }

    private AccountAlert BuildAlert(AlertListEntry entry, Dictionary<string, WatchedItemReadModel> items)
    {
        var (alert, item) = (entry.Alert, entry.Item);
        var isPercentage = AlertRule.IsPercentage(alert.ConditionType);
        var watched = item is null ? null : items.GetValueOrDefault(item.Path);
        AccountScene? scene = null;
        if (watched is not null)
        {
            scene = BuildScene(watched, isPercentage ? null : alert.ThresholdValue);
        }
        else if (item is not null)
        {
            var (name, kind) = AccountScene.Split(item.ItemName, item.HasOtherVariants ? item.VariantLabel : null);
            scene = new AccountScene(name, kind, item.Path, item.ImageSourceUrl, pictureColour.GetHueStep(item.ImageSourceUrl, item.GameSlug), alertText.Price(item));
        }

        var isWatching = alert is { IsEnabled: true, State: AlertState.Active or AlertState.CoolingDown };
        return new AccountAlert(
            alert.Identifier,
            AccountPaths.AlertForm + QueryString.Create(AlertFormModel.AlertParameter, alert.Identifier.ToString(CultureInfo.InvariantCulture)),
            scene,
            alertText.Condition(alert, item),
            StateOf(alert, item),
            isWatching,
            alert.PriceBasis == AlertPriceBasis.LowestAsk && !isPercentage);
    }

    private string? StateOf(Alert alert, Data.AccountServices.AlertItems.AlertItem? item)
    {
        var current = alert.PriceBasis == AlertPriceBasis.LowestAsk ? item?.LowestAsk : item?.ReferencePrice;
        return alert.State switch
        {
            AlertState.Triggered when alert.LastTriggeredAtUtc is { } reachedAtUtc =>
                text["Reached", formatter.FormatAxisDate(new DateTimeOffset(DateTime.SpecifyKind(reachedAtUtc, DateTimeKind.Utc)))].Value,
            AlertState.Paused => text["Paused"].Value,
            AlertState.ChannelFailed => text["ChannelFailed"].Value,
            _ when !AlertRule.IsPercentage(alert.ConditionType) && current is > 0m && alert.ThresholdValue is { } threshold && !AlertRule.IsMet(alert.ConditionType, threshold, current.Value) =>
                text["ToGo", formatter.FormatChangePercent(Math.Abs(threshold - current.Value) / current.Value * 100m).TrimStart('+').Replace(".0%", "%", StringComparison.Ordinal)].Value,
            _ => null,
        };
    }

    private AccountScene BuildScene(WatchedItemReadModel item, decimal? target)
    {
        var (name, kind) = AccountScene.Split(item.ItemName, item.VersionLabel);
        return new AccountScene(
            name,
            kind,
            PageUrl(item),
            item.ImageSourceUrl,
            pictureColour.GetHueStep(item.ImageSourceUrl, item.GameSlug),
            item.Price is { } price ? formatter.FormatPrice(price, item.CurrencyCode) : string.Empty,
            AlertGraph.Build(item.Closes.Select(close => close.Value).ToList(), item.Price, target));
    }

    private async Task SuggestAsync(HashSet<string> known, CancellationToken cancellationToken)
    {
        var overview = await homePageQuery.GetAsync(cancellationToken);
        Suggestions = overview.TopItems
            .Select(item => (Item: item, Path: HomeModel.ItemPath(item.GameSlug, item.ItemSlug)))
            .Where(entry => !string.IsNullOrWhiteSpace(entry.Item.ImageSourceUrl) && !known.Contains(entry.Path))
            .Take(watchlistOptions.Value.SuggestionCount)
            .Select(entry => new ItemGridEntry(
                entry.Item.ItemName,
                new AlertDraft(entry.Path, null, null).ToPath(),
                entry.Item.ImageSourceUrl,
                entry.Item.ReferencePrice.Amount,
                WatchPath: entry.Path))
            .ToList();
    }
}
