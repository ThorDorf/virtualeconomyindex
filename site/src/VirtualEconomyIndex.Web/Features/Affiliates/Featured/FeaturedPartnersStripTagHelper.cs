using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

/// <summary>
/// <c>&lt;featured-partners-strip /&gt;</c>: every active partner, each with its label, for the top of <c>/marketplaces/</c> (plan section
/// 5.4). The first place changes daily. Renders nothing without an active partner.
/// </summary>
[HtmlTargetElement("featured-partners-strip", TagStructure = TagStructure.WithoutEndTag)]
public sealed class FeaturedPartnersStripTagHelper(FeaturedPartnerSelector selector, FeaturedMarketplaceRenderer renderer) : TagHelper
{
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.SuppressOutput();
        foreach (var partner in selector.GetActivePartners())
        {
            output.Content.AppendHtml(await renderer.RenderAsync(ViewContext, partner, itemSlug: null, variantSlug: null, totalBuyerPrice: null));
        }
    }
}
