# Featured marketplace

A labelled "Featured marketplace - Sponsored" block (plan section 5.4), off by default and placed in no page yet.

- `<featured-marketplace variant-identifier="…" item-slug="…" variant-slug="…" />` shows one partner. Put it below the comparison table, never inside a `table` (decision MON-5).
- `<featured-partners-strip />` shows every active partner, for the top of `/marketplaces/`.

Both render nothing unless `Affiliates:Featured:Enabled` is true and a partner is inside its dates. The partner is (day number + variant identifier) modulo the number of active partners, so every visitor gets the same HTML (decision HOST-2).

To add a partner, set `MarketplaceSlug` (a configured marketplace), `CopyResourceKey` (`DefaultCopy`, or a new key in `FeaturedMarketplace.resx`), `StartsOn`, `EndsOn` and optionally `DiscountCode`. The site does not start with more than three partners, an unknown slug, a missing text or a marketplace in `Advertising:BlockedAdvertiserDomains` (decision POS-5). `DiscountCode` is for the partner's profile page; this module does not show it.
