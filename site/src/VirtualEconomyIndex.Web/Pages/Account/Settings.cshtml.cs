using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Api.Keys;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.Newsletter;
using VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;
using VirtualEconomyIndex.Web.Features.Accounts.Visits;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary><c>/account/settings/</c>: the address, signing out, a copy of the data and the way to deletion.</summary>
public sealed class SettingsModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IAlertService alertService,
    AlertText alertText,
    ISavedWatchlistService savedWatchlistService,
    INewsletterService newsletterService,
    IApiKeyService apiKeyService,
    AccountVisitService visitService,
    IConfiguration configuration,
    IStringLocalizer<SettingsModel> text) : AccountPageModel
{
    public const string ActionField = "action";
    public const string SignOutAction = "sign-out";
    public const string SignOutEverywhereAction = "sign-out-everywhere";
    public const string DownloadAction = "download";
    public const string StopWeeklyAction = "stop-weekly";

    private const string DownloadFileName = "virtual-economy-index-account.json";

    private static readonly JsonSerializerOptions DownloadOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public string? Address { get; private set; }

    /// <summary>Whether the reader can sign up for the weekly email here.</summary>
    public bool OffersWeekly { get; private set; }

    public bool OffersDataKey => configuration.GetValue<bool>(ApiOptions.EnabledKey);

    public bool GetsWeekly { get; private set; }

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.Settings;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await userManager.GetUserAsync(User) is not { } user)
        {
            return await LeaveAsync();
        }

        Address = user.Email;
        GetsWeekly = Address is not null && await newsletterService.IsSubscribedAsync(Address, cancellationToken);
        OffersWeekly = !GetsWeekly && NewsletterOptions.IsOn(configuration);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromForm(Name = ActionField)] string? action, CancellationToken cancellationToken)
    {
        if (action == SignOutAction || await userManager.GetUserAsync(User) is not { } user)
        {
            return await LeaveAsync();
        }

        switch (action)
        {
            case SignOutEverywhereAction:
                await userManager.UpdateSecurityStampAsync(user);
                return await LeaveAsync();
            case StopWeeklyAction when user.Email is { } address:
                await newsletterService.StopAsync(address, cancellationToken);
                return SeeOther(AccountPaths.Settings);
            case DownloadAction:
                return File(await BuildDownloadAsync(user, cancellationToken), "application/json", DownloadFileName);
            default:
                return BadRequest();
        }
    }

    private async Task<IActionResult> LeaveAsync()
    {
        await signInManager.SignOutAsync();
        return SeeOther("/");
    }

    private async Task<byte[]> BuildDownloadAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var alerts = await alertService.ListAsync(user.Id, cancellationToken);
        var dataKey = await apiKeyService.FindAsync(user.Id, cancellationToken);
        return JsonSerializer.SerializeToUtf8Bytes(
            new
            {
                user.Email,
                user.CreatedAtUtc,
                user.LastSignedInAtUtc,
                LastVisits = await visitService.ReadAsync(user.Id, cancellationToken),
                Alerts = alerts.Select(entry => new
                {
                    Item = entry.Item?.DisplayName,
                    Page = entry.Item?.Path,
                    Condition = alertText.Condition(entry.Alert, entry.Item),
                    State = entry.Alert.State.ToString(),
                    entry.Alert.IsRepeating,
                    entry.Alert.CreatedAtUtc,
                    entry.Alert.LastTriggeredAtUtc,
                    entry.Alert.TriggerCount,
                }),
                GetsWeeklyEmail = user.Email is not null && await newsletterService.IsSubscribedAsync(user.Email, cancellationToken),
                DataKey = dataKey is null ? null : new { dataKey.Name, Starts = dataKey.VisibleText, dataKey.CreatedAtUtc, dataKey.UsedToday },
                Watchlist = await savedWatchlistService.ListAsync(user.Id, cancellationToken),
            },
            DownloadOptions);
    }
}
