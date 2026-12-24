using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;
using VirtualEconomyIndex.Web.Features.Accounts.Scene;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>
/// <c>/account/sign-in/confirm/</c>, the page of the link in the email. In the browser that asked for the link it signs in at once
/// (<see cref="SignInRequestCookie"/>). Anywhere else opening it changes nothing, because mail programs open links by themselves; its
/// button uses the link. When the link carries an alert, signing in saves it.
/// </summary>
[AccountPage(AllowsSignedOut = true)]
public sealed class SignInConfirmModel(
    IMagicLinkService magicLinkService,
    SignInLinkSender linkSender,
    SignInRequestCookie cookie,
    SignInManager<ApplicationUser> signInManager,
    IAlertService alertService,
    AlertText alertText,
    MoveEmailService moveEmailService,
    AccountSceneBuilder sceneBuilder,
    IOptions<AccountsOptions> options,
    IConfiguration configuration,
    TimeProvider timeProvider,
    IStringLocalizer<SignInConfirmModel> text) : AccountPageModel
{
    public const string TokenParameter = "token";

    /// <summary>The claim with the time of the sign-in, in seconds since 1970.</summary>
    public const string SignedInAtClaim = "auth_time";

    /// <summary>Sent by a browser that loads a page before anybody asked for it.</summary>
    private const string PurposeHeader = "Sec-Purpose";

    public string? Token { get; private set; }

    public string ReturnPath { get; private set; } = AccountPaths.Overview;

    /// <summary>The address the link signs in, or null when the link no longer works.</summary>
    public string? Address { get; private set; }

    /// <summary>The alert the link saves, such as "Falls to $25.00", or null.</summary>
    public string? AlertCondition { get; private set; }

    /// <summary>True when the spent link tells where a new one goes.</summary>
    public bool CanSendAgain { get; private set; }

    public bool HasTooMany { get; private set; }

    public AccountScene? Scene { get; private set; }

    public int ExpiryMinutes => options.Value.SignInLinkExpiryMinutes;

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.SignInConfirm;

    public async Task<IActionResult> OnGetAsync(
        [FromQuery(Name = TokenParameter)] string? token,
        [FromQuery(Name = AccountPaths.ReturnParameter)] string? returnPath,
        CancellationToken cancellationToken)
    {
        (Token, ReturnPath) = (token, AccountPaths.ReturnPathOrDefault(returnPath));
        Address = await magicLinkService.FindAddressAsync(token, cancellationToken);
        if (Address is null && IsSignedIn)
        {
            // The link was pressed a second time: its work is done.
            return SeeOther(ReadDraft() is null ? ReturnPath : AccountPaths.Overview);
        }

        return Address is not null && HttpMethods.IsGet(Request.Method) && !Request.Headers.ContainsKey(PurposeHeader) && cookie.Read(HttpContext)?.Address == Address
            ? await UseAsync()
            : await ShowAsync(cancellationToken);
    }

    public Task<IActionResult> OnPostAsync(
        [FromForm(Name = TokenParameter)] string? token,
        [FromForm(Name = AccountPaths.ReturnParameter)] string? returnPath)
    {
        (Token, ReturnPath) = (token, AccountPaths.ReturnPathOrDefault(returnPath));
        return UseAsync();
    }

    /// <summary>Sends a new link to the address of the one that has run out.</summary>
    public async Task<IActionResult> OnPostAgainAsync(
        [FromForm(Name = TokenParameter)] string? token,
        [FromForm(Name = AccountPaths.ReturnParameter)] string? returnPath,
        CancellationToken cancellationToken)
    {
        (Token, ReturnPath) = (token, AccountPaths.ReturnPathOrDefault(returnPath));
        if (await magicLinkService.FindAddressOfSpentAsync(token, cancellationToken) is not { } address)
        {
            return SeeOther(AccountPaths.SignInWithReturn(ReturnPath));
        }

        if (await linkSender.SendAsync(new SignInRequest(address, ReturnPath, ShowsAddress: false), HttpContext))
        {
            return SeeOther(AccountPaths.SignInSent);
        }

        HasTooMany = true;
        Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return await ShowAsync(cancellationToken);
    }

    private async Task<IActionResult> UseAsync()
    {
        // A second click ends the first request. The link is used only once, so everything that hangs on it must still finish.
        if (await magicLinkService.ConsumeAsync(Token, CancellationToken.None) is not { } user)
        {
            return IsSignedIn ? SeeOther(AccountPaths.Overview) : await ShowAsync(CancellationToken.None);
        }

        cookie.Delete(HttpContext);
        var signedInAt = timeProvider.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        await signInManager.SignInWithClaimsAsync(user, new AuthenticationProperties { IsPersistent = true }, [new Claim(SignedInAtClaim, signedInAt)]);
        if (ReadDraft() is not { } draft)
        {
            if (MoveEmailRequest.FromReturnPath(ReturnPath) is not { } wish || !MoveEmailOptions.IsOn(configuration))
            {
                return SeeOther(ReturnPath);
            }

            await moveEmailService.JoinAsync(user.Id, wish, CancellationToken.None);
            return SeeOther(MoveEmailRequest.DonePath);
        }

        // When it can no longer be saved, the form opens with the alert filled in and says why.
        return await alertService.CreateAsync(user.Id, draft, CancellationToken.None) == AlertSaveStatus.Saved
            ? SeeOther(OverviewModel.SavedPath)
            : SeeOther(draft.ToPath());
    }

    private async Task<PageResult> ShowAsync(CancellationToken cancellationToken)
    {
        Address = await magicLinkService.FindAddressAsync(Token, cancellationToken);
        CanSendAgain = Address is null && !HasTooMany && await magicLinkService.FindAddressOfSpentAsync(Token, cancellationToken) is not null;
        Scene = await sceneBuilder.ForReturnPathAsync(ReturnPath, cancellationToken);
        if (ReadDraft() is { Choice: { } choice } draft && draft.TryReadThreshold(out var threshold) && await alertService.FindItemAsync(draft.ItemPath, cancellationToken) is { } item)
        {
            AlertCondition = alertText.Condition(choice, threshold, draft.PriceBasis, item.CurrencyCode);
        }
        else if (await moveEmailService.FindAskAsync(ReturnPath, cancellationToken) is { } ask)
        {
            AlertCondition = ask.Condition;
        }
        else
        {
            Scene = Scene is null ? null : Scene with { Email = null };
        }

        return Page();
    }

    private AlertDraft? ReadDraft() => configuration.GetValue<bool>(AlertsOptions.FeatureKey) ? AlertDraft.FromReturnPath(ReturnPath) : null;
}
