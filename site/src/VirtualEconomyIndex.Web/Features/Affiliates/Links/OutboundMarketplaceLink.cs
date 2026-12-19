namespace VirtualEconomyIndex.Web.Features.Affiliates.Links;

/// <summary>An outbound marketplace link as a page renders it: a site-relative <paramref name="Url"/>, never a marketplace address.</summary>
/// <param name="Url">Site-relative address under <c>/go/</c>.</param>
/// <param name="IsAffiliate">Whether the marketplace has its affiliate programme switched on.</param>
/// <param name="Rel">The <c>rel</c> attribute value.</param>
/// <param name="LabelText">The visible label, or <c>null</c> when the link carries none.</param>
public sealed record OutboundMarketplaceLink(string Url, bool IsAffiliate, string Rel, string? LabelText);
