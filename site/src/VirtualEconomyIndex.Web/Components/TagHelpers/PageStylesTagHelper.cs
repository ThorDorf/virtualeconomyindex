using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.Layout;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// <c>&lt;page-styles /&gt;</c>: prints one <c>&lt;link rel="stylesheet"&gt;</c> per style sheet required on the page. The layout
/// writes it after <c>site.css</c>; the body is rendered before the layout, so every name is known by then.
/// </summary>
[HtmlTargetElement("page-styles", TagStructure = TagStructure.WithoutEndTag)]
public sealed class PageStylesTagHelper(IPageStyleRegistry pageStyleRegistry, IFileVersionProvider fileVersionProvider) : TagHelper
{
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = null;
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Content.Clear();

        var pathBase = ViewContext.HttpContext.Request.PathBase;
        foreach (var styleName in pageStyleRegistry.RequiredStyleNames)
        {
            var source = fileVersionProvider.AddFileVersionToPath(pathBase, "/" + PageStyleRegistry.StylePath(styleName));
            output.Content.AppendHtml("<link rel=\"stylesheet\" href=\"")
                .AppendHtml(HtmlEncoder.Default.Encode(source))
                .AppendHtml("\">\n");
        }
    }
}
