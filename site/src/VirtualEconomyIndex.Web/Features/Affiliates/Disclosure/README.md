# Affiliate disclosure

`<affiliate-disclosure />` writes the disclosure sentence of plan section 5.3 (resource key `TableDisclosure`) with a link "How we make money" to `/legal/affiliate-disclosure/`. It renders whether or not a programme is enabled, so public HTML does not change when a deal is signed.

`<paying-marketplace-list />` lists every marketplace with `AffiliateEnabled` (configuration `Marketplaces:<ConnectorName>`), ordered by name; an empty list renders resource key `NoPayingMarketplaces`. `IsFeaturedPartner` comes from `IFeaturedPartnerSource`, which MON-010 implements; until then it is false.
