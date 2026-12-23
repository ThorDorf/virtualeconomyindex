using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>
/// <c>/account/sign-in/confirm/</c>, the page of the link in the email. Opening it changes nothing, because mail programs open
/// links by themselves; its button uses the link. When the link carries an alert, the same press saves it.
/// </summary>
[AccountPage(AllowsSignedOut = true)]
public sealed class SignInConfirmModel(
    IMagicLinkService magicLinkService,
    SignInManager<ApplicationUser> signInManager,
    IAlertService alertService,
    AlertText alertText,
    AlertGraphReader graphReader,
    IItemPictureColour pictureColour,
    IConfiguration configuration,
    TimeProvider timeProvider,
    IStringLocalizer<SignInConfirmModel> text) : AccountPageModel
{
    public const string TokenParameter = "token";

    /// <summary>The claim with the time of the sign-in, in seconds since 1970.</summary>
    public const string SignedInAtClaim = "auth_time";

    public string? Token { get; private set; }

    public string ReturnPath { get; private set; } = AccountPaths.Overview;

    /// <summary>The address the link signs in, or null when the link no longer works.</summary>
    public string? Address { get; private set; }

    /// <summary>The alert the link saves, such as "Falls to $25.00", or null.</summary>
    public string? AlertCondition { get; private set; }

    /// <summary>The item of that alert.</summary>
    public AlertItemCard? AlertCard { get; private set; }

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.SignInConfirm;

    public async Task<IActionResult> OnGetAsync(
        [FromQuery(Name = TokenParameter)] string? token,
        [FromQuery(Name = AccountPaths.ReturnParameter)] string? returnPath,
        CancellationToken cancellationToken)
    {
        (Token, ReturnPath) = (token, AccountPaths.ReturnPathOrDefault(returnPath));
        Address = await magicLinkService.FindAddressAsync(token, cancellationToken);
        if (Address is not null && ReadDraft() is { } draft && await alertService.FindItemAsync(draft.ItemPath, cancellationToken) is { } item)
        {
            draft.TryReadThreshold(out var threshold);
            AlertCondition = draft.Choice is { } choice ? alertText.Condition(choice, threshold, draft.PriceBasis, item.CurrencyCode) : null;
            AlertCard = new AlertItemCard(
                item,
                pictureColour.GetHueStep(item.ImageSourceUrl, item.GameSlug),
                alertText.Price(item),
                await graphReader.ReadAsync(item, draft.Choice is { IsPercentage: false } ? threshold : null, cancellationToken));
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(
        [FromForm(Name = TokenParameter)] string? token,
        [FromForm(Name = AccountPaths.ReturnParameter)] string? returnPath)
    {
        ReturnPath = AccountPaths.ReturnPathOrDefault(returnPath);
        // A second click ends the first request. The link is used only once, so everything that hangs on it must still finish.
        if (await magicLinkService.ConsumeAsync(token, CancellationToken.None) is not { } user)
        {
            return Page();
        }

        var signedInAt = timeProvider.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        await signInManager.SignInWithClaimsAsync(user, new AuthenticationProperties { IsPersistent = true }, [new Claim(SignedInAtClaim, signedInAt)]);
        if (ReadDraft() is not { } draft)
        {
            return SeeOther(ReturnPath);
        }

        // When it can no longer be saved, the form opens with the alert filled in and says why.
        return await alertService.CreateAsync(user.Id, draft, CancellationToken.None) == AlertSaveStatus.Saved
            ? SeeOther(AlertListModel.SavedPath)
            : SeeOther(draft.ToPath());
    }

    private AlertDraft? ReadDraft() => configuration.GetValue<bool>(AlertsOptions.FeatureKey) ? AlertDraft.FromReturnPath(ReturnPath) : null;
}
