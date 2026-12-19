using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;

/// <summary>
/// <c>&lt;paying-marketplace-list /&gt;</c>: an unordered list of the marketplaces with a paying affiliate programme, or the sentence
/// <c>NoPayingMarketplaces</c> when there are none. It renders the short code <c>{{table:paying-marketplaces}}</c> (workstream CNT).
/// </summary>
[HtmlTargetElement("paying-marketplace-list", TagStructure = TagStructure.WithoutEndTag)]
public sealed class PayingMarketplaceListTagHelper(
    IPayingMarketplaceListProvider provider,
    IStringLocalizer<Disclosure> localizer) : TagHelper
{
    public const string ListCssClass = "paying-marketplace-list";
    public const string EmptyCssClass = "paying-marketplace-list-empty";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        var marketplaces = provider.Get();
        output.TagMode = TagMode.StartTagAndEndTag;
        if (marketplaces.Count == 0)
        {
            output.TagName = "p";
            output.Attributes.SetAttribute("class", EmptyCssClass);
            output.Content.SetContent(localizer["NoPayingMarketplaces"].Value);
            return;
        }

        output.TagName = "ul";
        output.Attributes.SetAttribute("class", ListCssClass);
        foreach (var marketplace in marketplaces)
        {
            var item = new TagBuilder("li");
            item.InnerHtml.Append(marketplace.Name);
            output.Content.AppendHtml(item);
        }
    }
}
