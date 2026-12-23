using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Accounts;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary><c>/account/deleted/</c>: where a visitor arrives after deleting the account.</summary>
[AccountPage(AllowsSignedOut = true)]
public sealed class DeletedModel(IStringLocalizer<DeletedModel> text) : AccountPageModel
{
    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.Deleted;

    public void OnGet()
    {
        // The page has no values of its own to load.
    }
}
