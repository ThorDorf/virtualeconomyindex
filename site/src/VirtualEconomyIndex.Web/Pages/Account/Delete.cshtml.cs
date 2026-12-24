using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.AccountDeletion;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>
/// <c>/account/delete/</c>: deletes the account at once. It needs a recent sign-in, so that an open browser is not enough; an
/// older session gets a new link that leads back here.
/// </summary>
public sealed class DeleteModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IAccountDeletionService deletionService,
    SignInLinkSender linkSender,
    IOptions<AccountsOptions> options,
    TimeProvider timeProvider,
    IStringLocalizer<DeleteModel> text) : AccountPageModel
{
    /// <summary>True when the sign-in is recent enough to delete.</summary>
    public bool IsFresh =>
        long.TryParse(User.FindFirstValue(SignInConfirmModel.SignedInAtClaim), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
        && timeProvider.GetUtcNow() - DateTimeOffset.FromUnixTimeSeconds(seconds) <= TimeSpan.FromMinutes(options.Value.FreshSignInMinutes);

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.Delete;

    public void OnGet()
    {
        // The page reads only the session.
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (await userManager.GetUserAsync(User) is not { Email: { } address } user)
        {
            await signInManager.SignOutAsync();
            return SeeOther("/");
        }

        if (!IsFresh)
        {
            if (await linkSender.SendAsync(new SignInRequest(address, AccountPaths.Delete, ShowsAddress: true), HttpContext))
            {
                return SeeOther(AccountPaths.SignInSent);
            }

            ModelState.AddModelError(string.Empty, text["TooManyLinks"].Value);
            Response.StatusCode = StatusCodes.Status429TooManyRequests;
            return Page();
        }

        await deletionService.DeleteAsync(user.Id, AccountDeletionReason.UserRequest, cancellationToken);
        await signInManager.SignOutAsync();
        return SeeOther(AccountPaths.Deleted);
    }
}
