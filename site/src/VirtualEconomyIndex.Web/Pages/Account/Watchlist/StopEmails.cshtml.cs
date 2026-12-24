using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>
/// <c>/account/watchlist/stop-emails/</c>, the link at the end of an email about the watchlist. For its signed-in owner opening it is
/// enough. Anywhere else it has one button, because mail programs open links by themselves; the unsubscribe button of a mail program
/// (RFC 8058) sends the same POST. It needs no anti-forgery token, because the token in the address is the proof.
/// </summary>
[IgnoreAntiforgeryToken]
[AccountPage(AllowsSignedOut = true)]
public sealed class StopEmailsModel(MoveEmailService service, IConfiguration configuration, IStringLocalizer<StopEmailsModel> text) : AccountPageModel
{
    /// <summary>Sent by a browser that loads a page before anybody asked for it.</summary>
    private const string PurposeHeader = "Sec-Purpose";

    public bool IsValid { get; private set; }

    public bool IsDone { get; private set; }

    /// <summary>Where the button posts to: the address of the link itself.</summary>
    public string FormAddress => PagePath + Request.QueryString;

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.MoveEmailsStop;

    public async Task OnGetAsync([FromQuery(Name = MoveEmailService.ListParameter)] long list, [FromQuery(Name = MoveEmailService.TokenParameter)] string? token, CancellationToken cancellationToken)
    {
        IsValid = IsLink(list, token);
        if (IsValid && HttpMethods.IsGet(Request.Method) && !Request.Headers.ContainsKey(PurposeHeader)
            && UserIdentifier is { } user && await service.IsOwnListAsync(user, list, cancellationToken))
        {
            await service.StopAsync(list, cancellationToken);
            IsDone = true;
        }
    }

    public async Task OnPostAsync([FromQuery(Name = MoveEmailService.ListParameter)] long list, [FromQuery(Name = MoveEmailService.TokenParameter)] string? token, CancellationToken cancellationToken)
    {
        IsValid = IsLink(list, token);
        if (IsValid)
        {
            await service.StopAsync(list, cancellationToken);
            IsDone = true;
        }
    }

    private bool IsLink(long list, string? token) => MoveEmailOptions.IsOn(configuration) && service.IsStopLink(list, token);
}
