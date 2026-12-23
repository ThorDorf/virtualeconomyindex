using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Accounts;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary><c>/account/sign-in/sent/</c>: says the same whether or not an email went out, so it tells nothing about an address.</summary>
[AccountPage(AllowsSignedOut = true)]
public sealed class SignInSentModel(IOptions<AccountsOptions> options, IStringLocalizer<SignInSentModel> text) : AccountPageModel
{
    public int ExpiryMinutes => options.Value.SignInLinkExpiryMinutes;

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.SignInSent;

    public void OnGet()
    {
        // The page has no values of its own to load.
    }
}
