# Affiliate destinations

`IAffiliateDestinationBuilder.BuildAsync(slug, variantIdentifier, cancellationToken)` returns the outbound destination of a displayed
marketplace (`null` otherwise). The base is `ListingUrlTemplate` filled with the variant's market hash name when the marketplace lists the
variant, else its stored `listing_url`, else `WebsiteUrl`. With `AffiliateEnabled` and a template the template
is applied; otherwise the plain base is returned with `IsAffiliateLink` false. A result that is not `https` or whose host is not in
`AffiliateAllowedHosts` (default: the host of `WebsiteUrl`) is rejected and logged. No request value ever enters the URL.

Keys per `Marketplaces:<ConnectorName>`: `ListingUrlTemplate`, `AffiliateEnabled` (false), `AffiliateUrlTemplate`, `AffiliateAllowedHosts`.
Placeholders of `ListingUrlTemplate`, which works without an affiliate programme: `{encodedMarketHashName}` (percent-encoded) and
`{marketHashNameSlug}` (lower case, every run of other characters than a-z and 0-9 is one hyphen; not the site's own slug).
Placeholders of `AffiliateUrlTemplate`: `{listingUrl}`, `{encodedListingUrl}`, `{websiteUrl}`. Startup fails when `AffiliateEnabled` is true for a host listed in
`Advertising:BlockedAdvertiserDomains` (decision POS-5).

A template such as `{listingUrl}&ref=code` also applies to the base `WebsiteUrl`, so give that marketplace a `WebsiteUrl` with a query string.
