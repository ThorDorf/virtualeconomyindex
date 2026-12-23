using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

namespace VirtualEconomyIndex.Web.Components.NewsletterLink;

/// <summary>The quiet line that offers the weekly email below a list. It prints nothing while the weekly email is switched off.</summary>
public sealed class NewsletterLinkViewComponent(IConfiguration configuration, IStringLocalizer<NewsletterLinkViewComponent> localizer) : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        if (!NewsletterOptions.IsOn(configuration))
        {
            return Content(string.Empty);
        }

        var link = new TagBuilder("a");
        link.Attributes["href"] = AccountPaths.Newsletter;
        link.Attributes["rel"] = "nofollow";
        link.InnerHtml.Append(localizer["Label"].Value);
        var line = new TagBuilder("p");
        line.AddCssClass("page-section text-center");
        line.InnerHtml.AppendHtml(link);
        return new HtmlContentViewComponentResult(line);
    }
}
