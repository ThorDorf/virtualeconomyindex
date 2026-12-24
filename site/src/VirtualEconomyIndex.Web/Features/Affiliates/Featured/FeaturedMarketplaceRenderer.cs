using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

/// <summary>Renders the labelled block of one partner, for both featured tag helpers.</summary>
public sealed class FeaturedMarketplaceRenderer(
    IHtmlHelper htmlHelper,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    IOptions<AffiliateDestinationOptions> destinationOptions,
    IConfiguration configuration,
    IStringLocalizer<FeaturedMarketplace> localizer)
{
    private const string ViewPath = "/Features/Affiliates/Featured/_FeaturedMarketplace.cshtml";

    public Task<IHtmlContent> RenderAsync(ViewContext viewContext, FeaturedPartnerOptions partner, string? itemSlug, string? variantSlug, PriceReadModel? totalBuyerPrice)
    {
        ArgumentNullException.ThrowIfNull(viewContext);
        ArgumentNullException.ThrowIfNull(partner);

        var link = linkBuilder.Build(partner.MarketplaceSlug, itemSlug, variantSlug, AffiliatePlacement.FeaturedModule);
        var connectorName = destinationOptions.Value.Marketplaces.First(entry => string.Equals(entry.Value.Slug, partner.MarketplaceSlug, StringComparison.Ordinal)).Key;
        var model = new FeaturedMarketplaceModel(
            configuration[$"{AffiliateDestinationOptions.SectionName}:{connectorName}:Name"] ?? connectorName,
            localizer[partner.CopyResourceKey].Value,
            link.Url,
            link.LabelText,
            totalBuyerPrice);
        ((IViewContextAware)htmlHelper).Contextualize(viewContext);
        return htmlHelper.PartialAsync(ViewPath, model);
    }
}
