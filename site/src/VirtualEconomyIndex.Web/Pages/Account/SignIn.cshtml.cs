using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;
using VirtualEconomyIndex.Web.Features.RateLimiting;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary><c>/account/sign-in/</c>: one field for the email address. The first sign-in creates the account.</summary>
[AccountPage(AllowsSignedOut = true)]
public sealed class SignInModel(IMagicLinkService magicLinkService, IRateLimitGate rateLimitGate, IStringLocalizer<SignInModel> text) : AccountPageModel
{
    public const string EmailField = "email";

    public string? Email { get; private set; }

    public string ReturnPath { get; private set; } = AccountPaths.Overview;

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.SignIn;

    public IActionResult OnGet([FromQuery(Name = AccountPaths.ReturnParameter)] string? returnPath)
    {
        ReturnPath = AccountPaths.ReturnPathOrDefault(returnPath);
        return IsSignedIn ? SeeOther(ReturnPath) : Page();
    }

    public async Task<IActionResult> OnPostAsync([FromForm(Name = EmailField)] string? email, [FromForm(Name = AccountPaths.ReturnParameter)] string? returnPath)
    {
        (Email, ReturnPath) = (email, AccountPaths.ReturnPathOrDefault(returnPath));
        if (!EmailAddressText.TryRead(email, out var address))
        {
            ModelState.AddModelError(EmailField, text["EmailInvalid"].Value);
            return Page();
        }

        if (!await rateLimitGate.TryAcquireAsync(RateLimitingPolicyNames.SignIn, RateLimitPartitionKeys.ForAddress(HttpContext), HttpContext.RequestAborted))
        {
            return AccountPageAttribute.TooManyRequests(HttpContext, RateLimitingPolicyNames.SignIn);
        }

        await magicLinkService.RequestAsync(address, ReturnPath, null, HttpContext);
        return SeeOther(AccountPaths.SignInSent);
    }
}
