using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary><c>/account/</c>: leads to the alerts, or to the settings while alerts are switched off.</summary>
public sealed class OverviewModel(IConfiguration configuration) : AccountPageModel
{
    protected override string PageTitle => string.Empty;

    protected override string PagePath => AccountPaths.Overview;

    public IActionResult OnGet() => SeeOther(configuration.GetValue<bool>(AlertsOptions.FeatureKey) ? AccountPaths.Alerts : AccountPaths.Settings);
}
