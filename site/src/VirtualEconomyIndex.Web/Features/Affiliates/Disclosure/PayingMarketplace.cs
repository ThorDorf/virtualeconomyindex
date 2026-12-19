namespace VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;

/// <summary>A marketplace with a paying affiliate programme, as listed on <c>/legal/affiliate-disclosure/</c>.</summary>
public sealed record PayingMarketplace(string Name, string Slug, bool IsFeaturedPartner);
