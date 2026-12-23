using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.Layout;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// <c>&lt;require-style name="…" /&gt;</c>: requires <c>wwwroot/styles/{name}.css</c> for the current page and prints nothing.
/// The layout prints each required style sheet once, in the head, through <c>&lt;page-styles /&gt;</c>.
/// </summary>
[HtmlTargetElement("require-style", TagStructure = TagStructure.WithoutEndTag)]
public sealed class RequireStyleTagHelper(IPageStyleRegistry pageStyleRegistry) : TagHelper
{
    /// <summary>The file name below <c>Styles/page-components/</c> without <c>.css</c>.</summary>
    public string Name { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        pageStyleRegistry.Require(Name);
        output.SuppressOutput();
    }
}
