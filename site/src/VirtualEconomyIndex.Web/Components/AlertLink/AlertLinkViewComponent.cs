using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;

namespace VirtualEconomyIndex.Web.Components.AlertLink;

/// <summary>The link "Email me at my price" on a stage. It prints nothing while accounts or alerts are switched off.</summary>
public sealed class AlertLinkViewComponent(IConfiguration configuration, IStringLocalizer<AlertLinkViewComponent> localizer) : ViewComponent
{
    /// <summary>Builds the link.</summary>
    /// <param name="path">The path of the item, version or case page.</param>
    public IViewComponentResult Invoke(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!configuration.GetValue<bool>(AccountsOptions.FeatureKey) || !configuration.GetValue<bool>(AlertsOptions.FeatureKey))
        {
            return Content(string.Empty);
        }

        var link = new TagBuilder("a");
        link.AddCssClass("item-stage__more");
        link.Attributes["href"] = AccountPaths.AlertForm + QueryString.Create(AlertDraft.ItemParameter, path);
        link.Attributes["rel"] = "nofollow";
        link.InnerHtml.Append(localizer["Label"].Value);
        return new HtmlContentViewComponentResult(new HtmlContentBuilder().AppendHtml(link));
    }
}
