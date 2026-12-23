using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Head;

namespace VirtualEconomyIndex.Web.Features.Accounts;

/// <summary>
/// The base of the account pages. A page that carries no <see cref="AccountPageAttribute"/> of its own needs a sign-in. It is
/// a class instead of a rule for the folder, because the watchlist page below <c>/account/</c> works without accounts.
/// </summary>
[AccountPage]
public abstract class AccountPageModel : PublicPageModel
{
    protected bool IsSignedIn => User.Identity?.IsAuthenticated == true;

    /// <summary>The identifier of the signed-in user, or null.</summary>
    protected long? UserIdentifier => UserIdentifierOf(User);

    /// <summary>The identifier of the signed-in user, or null.</summary>
    public static long? UserIdentifierOf(ClaimsPrincipal user) =>
        long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None, CultureInfo.InvariantCulture, out var identifier) ? identifier : null;

    protected abstract string PageTitle { get; }

    protected abstract string PagePath { get; }

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        Metadata.Title = PageTitle;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = IndexState.NoIndex;
        Metadata.RobotsDirectiveOverride = RobotsDirectiveResolver.NoIndexNoFollowDirective;
        base.OnPageHandlerExecuting(context);
    }

    protected StatusCodeResult SeeOther(string path) => AccountPageAttribute.SeeOther(Response, path);
}
