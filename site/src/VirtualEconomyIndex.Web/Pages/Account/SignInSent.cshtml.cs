using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;
using VirtualEconomyIndex.Web.Features.Accounts.Scene;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>
/// <c>/account/sign-in/sent/</c>: where the link went, the way to that mailbox, and what to do when nothing arrives. It says the
/// same with and without an account, so it tells nothing about an address.
/// </summary>
[AccountPage(AllowsSignedOut = true)]
public sealed class SignInSentModel(SignInRequestCookie cookie, SignInLinkSender linkSender, AccountSceneBuilder sceneBuilder, IStringLocalizer<SignInSentModel> text) : AccountPageModel
{
    private const string AgainParameter = "again";

    private SignInRequest? request;

    public AccountScene? Scene { get; private set; }

    public string? ShownAddress => request is { ShowsAddress: true } ? request.Address : null;

    public Mailbox? Mailbox => Mailbox.Of(request?.Address);

    public bool IsForAlert => AlertDraft.FromReturnPath(request?.ReturnPath ?? string.Empty) is not null || IsForMoveEmails;

    private bool IsForMoveEmails => MoveEmailRequest.FromReturnPath(request?.ReturnPath ?? string.Empty) is not null;

    public bool CanSendAgain => request is not null && !IsSentAgain && !HasTooMany;

    public bool IsSentAgain { get; private set; }

    public bool HasTooMany { get; private set; }

    /// <summary>The form that the visitor came from, as it was filled in.</summary>
    public string ChangePath => request is null ? AccountPaths.SignIn : IsForAlert && !IsForMoveEmails ? request.ReturnPath : AccountPaths.SignInWithReturn(request.ReturnPath);

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.SignInSent;

    public async Task OnGetAsync([FromQuery(Name = AgainParameter)] int again, CancellationToken cancellationToken)
    {
        IsSentAgain = again == 1;
        await ShowAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (cookie.Read(HttpContext) is not { } sent)
        {
            return SeeOther(AccountPaths.SignIn);
        }

        if (await linkSender.SendAsync(sent, HttpContext))
        {
            return SeeOther(AccountPaths.SignInSent + QueryString.Create(AgainParameter, "1"));
        }

        HasTooMany = true;
        Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await ShowAsync(cancellationToken);
        return Page();
    }

    private async Task ShowAsync(CancellationToken cancellationToken)
    {
        request = cookie.Read(HttpContext);
        Scene = await sceneBuilder.ForReturnPathAsync(request?.ReturnPath ?? AccountPaths.Overview, cancellationToken);
        Scene = IsForAlert ? Scene : Scene is null ? null : Scene with { Email = null };
    }
}
