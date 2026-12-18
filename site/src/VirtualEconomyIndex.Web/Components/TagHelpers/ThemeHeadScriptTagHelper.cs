using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.HeadScript;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// <c>&lt;theme-head-script /&gt;</c>: prints the inline no-flash script (design document section 9.5) unencoded.
/// Written once, first in the layout's head after the character set.
/// </summary>
[HtmlTargetElement("theme-head-script", TagStructure = TagStructure.WithoutEndTag)]
public sealed class ThemeHeadScriptTagHelper : TagHelper
{
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = null;
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Content.Clear();
        output.Content.AppendHtml("<script>").AppendHtml(ThemeHeadScript.Content).AppendHtml("</script>");
    }
}
