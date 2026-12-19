using System.Text;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Links;

internal sealed class OutboundMarketplaceLinkBuilder(
    IOptions<AffiliateDestinationOptions> options,
    IStringLocalizer<Links> localizer) : IOutboundMarketplaceLinkBuilder
{
    internal const string RedirectPathPrefix = "/go/";
    internal const string AffiliateRelationship = "sponsored nofollow noopener";
    internal const string PlainRelationship = "nofollow noopener";
    internal const string AffiliateLabelKey = "AffiliateLabel";

    public OutboundMarketplaceLink Build(string marketplaceSlug, string? itemSlug, string? variantSlug, AffiliatePlacement placement)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(marketplaceSlug);

        var url = new StringBuilder(RedirectPathPrefix)
            .Append(Uri.EscapeDataString(marketplaceSlug))
            .Append('/');
        var separator = '?';
        Append(url, ref separator, "item", itemSlug);
        Append(url, ref separator, "variant", variantSlug);
        Append(url, ref separator, "placement", placement == AffiliatePlacement.Unknown ? null : placement.ToString());

        var isAffiliate = IsAffiliate(marketplaceSlug);
        return isAffiliate
            ? new OutboundMarketplaceLink(url.ToString(), true, AffiliateRelationship, localizer[AffiliateLabelKey].Value)
            : new OutboundMarketplaceLink(url.ToString(), false, PlainRelationship, null);
    }

    private bool IsAffiliate(string marketplaceSlug)
    {
        foreach (var marketplace in options.Value.Marketplaces.Values)
        {
            if (string.Equals(marketplace.Slug, marketplaceSlug, StringComparison.Ordinal))
            {
                return marketplace.AffiliateEnabled;
            }
        }

        return false;
    }

    private static void Append(StringBuilder url, ref char separator, string name, string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        url.Append(separator).Append(name).Append('=').Append(Uri.EscapeDataString(value));
        separator = '&';
    }
}
