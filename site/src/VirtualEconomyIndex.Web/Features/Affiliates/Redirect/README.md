# Outbound redirect

`GET /go/{marketplaceSlug}/?item=&variant=&placement=` (plan section 5.2 rules 1 to 4).

- The variant is resolved from the `item` and `variant` slugs (`IAffiliateRedirectVariantResolver`). An unknown item or variant, a
  variant without an item, an item slug used by more than one game, or a marketplace that `IAffiliateDestinationBuilder` does not
  return answers 404.
- The answer is 302 to the builder's URL, with `Cache-Control: no-store` and `X-Robots-Tag: noindex, nofollow`. No request value
  (`url`, `destination` or anything else) enters the target. No cookie is read or set. The global `Pages` limiter applies.
- One `affiliate_clicks` row per click (`IAffiliateClickWriter`): time, marketplace, variant, `placement` (`AffiliatePlacement`, anything
  else `Unknown`), `is_affiliate_link`, `country_code` null, `device_class` (`DeviceClassDetector`), `page_type` from the same-origin
  `Referer` (`RefererPageTypeMapper`) and `address_hash` (`DailySaltedAddressHasher`: SHA-256 of the address plus a salt held in memory
  and replaced at 00:00 Coordinated Universal Time). The salt, the address and the user agent are never stored or logged.
- A user agent containing a token of `Affiliates:CrawlerUserAgentTokens` is redirected but not logged. A failed insert is logged and the
  redirect still happens.
