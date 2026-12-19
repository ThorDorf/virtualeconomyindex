# Affiliate destinations

`IAffiliateDestinationBuilder.BuildAsync(slug, variantIdentifier, cancellationToken)` returns the outbound destination of a displayed
marketplace (`null` otherwise). The base is the variant's `listing_url`, else `WebsiteUrl`. With `AffiliateEnabled` and a template the template
is applied; otherwise the plain base is returned with `IsAffiliateLink` false. A result that is not `https` or whose host is not in
`AffiliateAllowedHosts` (default: the host of `WebsiteUrl`) is rejected and logged. No request value ever enters the URL.

Keys per `Marketplaces:<ConnectorName>`: `AffiliateEnabled` (false), `AffiliateUrlTemplate`, `AffiliateAllowedHosts`.
Placeholders: `{listingUrl}`, `{encodedListingUrl}`, `{websiteUrl}`. Startup fails when `AffiliateEnabled` is true for a host listed in
`Advertising:BlockedAdvertiserDomains` (decision POS-5).
