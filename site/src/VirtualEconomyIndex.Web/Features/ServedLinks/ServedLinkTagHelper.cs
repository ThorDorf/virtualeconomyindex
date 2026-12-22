using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace VirtualEconomyIndex.Web.Features.ServedLinks;

/// <summary>
/// Every link in a view passes here, so that no page links to an item, case, collection or index page that does not answer:
/// such a link becomes plain text (a <c>span</c> with the same class) and starts to link by itself once the page is served.
/// </summary>
[HtmlTargetElement("a", Attributes = HrefAttributeName)]
public sealed class ServedLinkTagHelper(ServedPages servedPages) : TagHelper
{
    private const string HrefAttributeName = "href";

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = null!;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        if (output.Attributes[HrefAttributeName]?.Value?.ToString() is not { } path)
        {
            return;
        }

        var served = await servedPages.ResolveAsync(path, ViewContext.HttpContext.RequestAborted);
        if (served is null)
        {
            output.TagName = "span";
            output.Attributes.RemoveAll(HrefAttributeName);
            output.Attributes.RemoveAll("rel");
            output.Attributes.RemoveAll("target");
        }
        else if (!ReferenceEquals(served, path))
        {
            output.Attributes.SetAttribute(HrefAttributeName, served);
        }
    }
}
