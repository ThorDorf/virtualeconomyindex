using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary><c>/account/alerts/</c>: what can be done with an alert. The alerts themselves stand on <c>/account/</c>, where the links of older emails lead on to.</summary>
[AccountPage(NeedsAlerts = true)]
public sealed class AlertListModel(IAlertService alertService) : AccountPageModel
{
    public const string AlertField = "alert";
    public const string ActionField = "action";
    public const string PauseAction = "pause";
    public const string ResumeAction = "resume";
    public const string DeleteAction = "delete";
    public const string RestartEmailAction = "restart-email";

    protected override string PageTitle => string.Empty;

    protected override string PagePath => AccountPaths.Alerts;

    public IActionResult OnGet() => SeeOther(AccountPaths.Overview + Request.QueryString);

    public async Task<IActionResult> OnPostAsync(
        [FromForm(Name = ActionField)] string? action,
        [FromForm(Name = AlertField)] long alertIdentifier,
        CancellationToken cancellationToken)
    {
        var user = UserIdentifier!.Value;
        switch (action)
        {
            case PauseAction:
                await alertService.PauseAsync(user, alertIdentifier, cancellationToken);
                break;
            case ResumeAction:
                await alertService.ResumeAsync(user, alertIdentifier, cancellationToken);
                break;
            case DeleteAction:
                await alertService.DeleteAsync(user, alertIdentifier, cancellationToken);
                break;
            case RestartEmailAction:
                await alertService.RestartEmailAsync(user, cancellationToken);
                break;
            default:
                return BadRequest();
        }

        return SeeOther(AccountPaths.Overview);
    }
}
