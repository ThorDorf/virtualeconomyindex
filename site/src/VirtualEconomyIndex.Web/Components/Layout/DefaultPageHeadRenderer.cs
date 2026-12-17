using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.Layout;

/// <summary>
/// Writes <c>&lt;title&gt;</c> from <c>ViewData["Title"]</c> followed by the resource <c>TitleSuffix</c>, and
/// <c>&lt;meta name="robots"&gt;</c> from <c>ViewData["RobotsDirective"]</c> when it is set. A page without a title
/// gets the resource <c>SiteName</c> as its title.
/// </summary>
public sealed class DefaultPageHeadRenderer : IPageHeadRenderer
{
    private readonly IStringLocalizer<Shared> sharedText;

    public DefaultPageHeadRenderer(IStringLocalizer<Shared> sharedText)
    {
        this.sharedText = sharedText;
    }

    public ValueTask<IHtmlContent> RenderAsync(ViewContext viewContext, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(viewContext);

        var encoder = HtmlEncoder.Default;
        var title = viewContext.ViewData[LayoutViewDataKeys.Title] as string;
        var fullTitle = string.IsNullOrWhiteSpace(title)
            ? sharedText["SiteName"].Value
            : title + sharedText["TitleSuffix"].Value;

        var content = new HtmlContentBuilder();
        content.AppendHtml("<title>").AppendHtml(encoder.Encode(fullTitle)).AppendHtml("</title>\n");

        if (viewContext.ViewData[LayoutViewDataKeys.RobotsDirective] is string robotsDirective
            && !string.IsNullOrWhiteSpace(robotsDirective))
        {
            content.AppendHtml("<meta name=\"robots\" content=\"")
                .AppendHtml(encoder.Encode(robotsDirective))
                .AppendHtml("\">\n");
        }

        return ValueTask.FromResult<IHtmlContent>(content);
    }
}
