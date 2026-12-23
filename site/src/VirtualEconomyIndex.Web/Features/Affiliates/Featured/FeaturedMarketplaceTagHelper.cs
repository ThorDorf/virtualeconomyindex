using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

/// <summary>
/// <c>&lt;featured-marketplace variant-identifier="…" item-slug="…" variant-slug="…" /&gt;</c>: the labelled module of plan section 5.4. It
/// belongs below the comparison table, never inside it (decision MON-5), and renders nothing without an active partner.
/// </summary>
[HtmlTargetElement("featured-marketplace", TagStructure = TagStructure.WithoutEndTag)]
public sealed class FeaturedMarketplaceTagHelper(
    FeaturedPartnerSelector selector,
    IMarketplaceComparisonQuery comparisonQuery,
    FeaturedMarketplaceRenderer renderer) : TagHelper
{
    public int VariantIdentifier { get; set; }

    public string? ItemSlug { get; set; }

    public string? VariantSlug { get; set; }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.SuppressOutput();
        if (selector.Select(VariantIdentifier) is not { } partner)
        {
            return;
        }

        var comparison = await comparisonQuery.GetAsync(VariantIdentifier, ViewContext.HttpContext.RequestAborted);
        var row = comparison?.Rows.FirstOrDefault(candidate => string.Equals(candidate.MarketplaceSlug, partner.MarketplaceSlug, StringComparison.Ordinal));
        output.Content.SetHtmlContent(await renderer.RenderAsync(ViewContext, partner, ItemSlug, VariantSlug, row?.TotalBuyerPrice));
    }
}
