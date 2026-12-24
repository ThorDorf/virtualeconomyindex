using Microsoft.AspNetCore.Razor.TagHelpers;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// <c>&lt;item-name text="AK-47 | Redline" /&gt;</c>: an item name in a heading. A name that needs two lines breaks after the
/// bar: each half is one inline block, and the bar never leaves the word before it. The star that Steam puts before knives
/// and gloves is left out.
/// </summary>
[HtmlTargetElement("item-name", TagStructure = TagStructure.WithoutEndTag)]
public sealed class ItemNameTagHelper : TagHelper
{
    public const string PartClass = "item-name__part";
    public const string BarClass = "item-name__bar";

    private const string Bar = " |";

    public string Text { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = null;
        output.TagMode = TagMode.StartTagAndEndTag;

        var name = Text.TrimStart('★', ' ');
        var barStart = name.IndexOf(Bar, StringComparison.Ordinal);
        if (barStart <= 0)
        {
            output.Content.SetContent(name);
            return;
        }

        var wordStart = name.LastIndexOf(' ', barStart - 1) + 1;
        var barEnd = barStart + Bar.Length;
        output.Content.AppendHtml("<span class=\"" + PartClass + "\">");
        output.Content.Append(name[..wordStart]);
        output.Content.AppendHtml("<span class=\"" + BarClass + "\">");
        output.Content.Append(name[wordStart..barEnd]);
        output.Content.AppendHtml("</span></span> <span class=\"" + PartClass + "\">");
        output.Content.Append(name[barEnd..].TrimStart());
        output.Content.AppendHtml("</span>");
    }
}
