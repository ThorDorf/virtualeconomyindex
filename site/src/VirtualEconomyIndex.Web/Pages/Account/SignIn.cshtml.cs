using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;
using VirtualEconomyIndex.Web.Features.Accounts.Scene;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary><c>/account/sign-in/</c>: one field for the email address, beside what an account is for. The first sign-in creates the account.</summary>
[AccountPage(AllowsSignedOut = true)]
public sealed class SignInModel(SignInLinkSender linkSender, AccountSceneBuilder sceneBuilder, IStringLocalizer<SignInModel> text) : AccountPageModel
{
    public const string EmailField = "email";

    public string? Email { get; private set; }

    public string ReturnPath { get; private set; } = AccountPaths.Overview;

    /// <summary>What the visitor came for, which the heading names.</summary>
    public string Purpose =>
        MoveEmailRequest.FromReturnPath(ReturnPath) is not null ? "MoveEmails"
        : ReturnPath.StartsWith(Watchlist.IndexModel.PagePath, StringComparison.Ordinal) ? "Watchlist"
        : ReturnPath.StartsWith(AccountPaths.DataKey, StringComparison.Ordinal) ? "DataKey"
        : "Account";

    public AccountScene? Scene { get; private set; }

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.SignIn;

    public async Task<IActionResult> OnGetAsync([FromQuery(Name = AccountPaths.ReturnParameter)] string? returnPath, CancellationToken cancellationToken)
    {
        ReturnPath = AccountPaths.ReturnPathOrDefault(returnPath);
        return IsSignedIn ? SeeOther(ReturnPath) : await ShowAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(
        [FromForm(Name = EmailField)] string? email,
        [FromForm(Name = AccountPaths.ReturnParameter)] string? returnPath,
        CancellationToken cancellationToken)
    {
        (Email, ReturnPath) = (email, AccountPaths.ReturnPathOrDefault(returnPath));
        if (!EmailAddressText.TryRead(email, out var address))
        {
            ModelState.AddModelError(EmailField, text["EmailInvalid"].Value);
            return await ShowAsync(cancellationToken);
        }

        if (await linkSender.SendAsync(new SignInRequest(address, ReturnPath, ShowsAddress: true), HttpContext))
        {
            return SeeOther(AccountPaths.SignInSent);
        }

        ModelState.AddModelError(EmailField, text["TooManyLinks"].Value);
        Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return await ShowAsync(cancellationToken);
    }

    private async Task<PageResult> ShowAsync(CancellationToken cancellationToken)
    {
        Scene = await sceneBuilder.ForReturnPathAsync(ReturnPath, cancellationToken);
        return Page();
    }
}
