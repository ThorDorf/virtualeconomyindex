using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.Layout;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// <c>&lt;require-script name="…" /&gt;</c>: requires <c>wwwroot/scripts/{name}.js</c> for the current page and prints
/// nothing. The layout prints each required script once through <c>&lt;page-scripts /&gt;</c>.
/// </summary>
[HtmlTargetElement("require-script", TagStructure = TagStructure.WithoutEndTag)]
public sealed class RequireScriptTagHelper : TagHelper
{
    private readonly IPageScriptRegistry pageScriptRegistry;

    public RequireScriptTagHelper(IPageScriptRegistry pageScriptRegistry)
    {
        this.pageScriptRegistry = pageScriptRegistry;
    }

    /// <summary>The script name: the file name below <c>wwwroot/scripts/</c> without <c>.js</c>.</summary>
    public string Name { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        pageScriptRegistry.Require(Name);
        output.SuppressOutput();
    }
}
