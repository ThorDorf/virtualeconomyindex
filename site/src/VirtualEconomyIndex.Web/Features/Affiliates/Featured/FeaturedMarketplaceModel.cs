using VirtualEconomyIndex.Data.Queries;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

/// <summary>What <c>_FeaturedMarketplace.cshtml</c> shows for one partner.</summary>
/// <param name="Name">The display name of the marketplace.</param>
/// <param name="Copy">The one line of copy.</param>
/// <param name="Url">The outbound address through <c>/go/</c>.</param>
/// <param name="AffiliateLabel">The label of an affiliate link, or null when the link is not one.</param>
/// <param name="TotalBuyerPrice">The partner's current total buyer price for the variant, or null.</param>
public sealed record FeaturedMarketplaceModel(string Name, string Copy, string Url, string? AffiliateLabel, PriceReadModel? TotalBuyerPrice);
