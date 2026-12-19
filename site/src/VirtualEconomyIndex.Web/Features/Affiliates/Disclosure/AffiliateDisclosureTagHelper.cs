using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;

/// <summary>
/// <c>&lt;affiliate-disclosure /&gt;</c>: the disclosure sentence above a comparison table (plan section 5.3, decision MON-5) with a link to
/// <c>/legal/affiliate-disclosure/</c>. It renders on every page that includes it, whether or not a programme is enabled.
/// </summary>
[HtmlTargetElement("affiliate-disclosure", TagStructure = TagStructure.WithoutEndTag)]
public sealed class AffiliateDisclosureTagHelper(IStringLocalizer<Disclosure> localizer) : TagHelper
{
    public const string LegalPagePath = "/legal/affiliate-disclosure/";
    public const string CssClass = "affiliate-disclosure";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = "p";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", CssClass);

        var link = new TagBuilder("a");
        link.Attributes["href"] = LegalPagePath;
        link.InnerHtml.Append(localizer["HowWeMakeMoney"].Value);

        output.Content.SetContent(localizer["TableDisclosure"].Value + " ");
        output.Content.AppendHtml(link);
    }
}
