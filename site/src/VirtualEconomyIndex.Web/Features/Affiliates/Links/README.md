# Outbound marketplace links

`IOutboundMarketplaceLinkBuilder.Build(marketplaceSlug, itemSlug, variantSlug, placement)` returns `OutboundMarketplaceLink(Url, IsAffiliate, Rel, LabelText)`.
`Url` is `/go/{slug}/` with the set parameters `item`, `variant`, `placement` in that order (never an absolute marketplace address).
`IsAffiliate` is `AffiliateEnabled` of the marketplace (options of the Destinations feature; unknown slug: false). Affiliate: `rel` `sponsored nofollow noopener`
and the label from resource key `AffiliateLabel` ("Affiliate link", Danish "Reklame"); otherwise `nofollow noopener` and no label.
`AffiliatePlacement.Unknown` adds no `placement` parameter.
