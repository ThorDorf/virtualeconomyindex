using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.Layout;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// <c>&lt;page-scripts /&gt;</c>: prints one <c>&lt;script type="module" src="/scripts/{name}.js?v={hash}"&gt;</c> per
/// script required on the page, in first-required order. Written once, last in the layout's body.
/// </summary>
[HtmlTargetElement("page-scripts", TagStructure = TagStructure.WithoutEndTag)]
public sealed class PageScriptsTagHelper : TagHelper
{
    private readonly IPageScriptRegistry pageScriptRegistry;
    private readonly IFileVersionProvider fileVersionProvider;

    public PageScriptsTagHelper(IPageScriptRegistry pageScriptRegistry, IFileVersionProvider fileVersionProvider)
    {
        this.pageScriptRegistry = pageScriptRegistry;
        this.fileVersionProvider = fileVersionProvider;
    }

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
        var encoder = HtmlEncoder.Default;
        foreach (var scriptName in pageScriptRegistry.RequiredScriptNames)
        {
            var source = fileVersionProvider.AddFileVersionToPath(pathBase, "/" + PageScriptRegistry.ScriptPath(scriptName));
            output.Content.AppendHtml("<script type=\"module\" src=\"")
                .AppendHtml(encoder.Encode(source))
                .AppendHtml("\"></script>\n");
        }
    }
}
