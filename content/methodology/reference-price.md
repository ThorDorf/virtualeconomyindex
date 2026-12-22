---
title: "Reference price: methodology"  # H1 of the page; 28 characters, kept as the task fixes it (content/README.md asks for 30 to 60)
slug: "reference-price"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How the reference price of a Counter-Strike 2 item is calculated: the median of the lowest asks across marketplaces, with the rules that remove outliers."  # 120 to 155 characters
type: methodology  # content type of this template
status: published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-22  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: reference-price  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-22
    change: "Prices of Albion Online count for a day after a player saw them"
  - date: 2026-12-22
    change: "With two marketplaces far apart, the lower ask counts"
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The reference price of a Counter-Strike 2 item is the median of the lowest asks across the eligible marketplaces for its variant, rounded to cents.

## Formula

Reference price = the median of the lowest asks across eligible marketplaces.

It is calculated for each variant separately:

- Sort the lowest asks of the eligible marketplaces from lowest to highest.
- With an odd count, the reference price is the middle value.
- With an even count, the reference price is the mean of the two middle values.
- The result is rounded to cents, and is never below one cent.
- Steam counts as one marketplace.

## Inputs and sources

A marketplace is eligible for a variant when all four conditions hold:

1. Its connector is enabled.
2. Its price is current. A price is current when it was confirmed within the last 6 hours. A price confirmed 6 to 72 hours ago is stale: it is shown greyed out and excluded from every metric. A price confirmed more than 72 hours ago is not shown. Albion Online is different: its prices are reported by players, and one counts for about a day after a player saw it.
3. It has at least one listing for the variant.
4. Its lowest ask is not rejected by the outlier filter described under edge cases.

Every lowest ask carries the name of its marketplace and the time it was last confirmed, so each reference price can be traced to its sources (DATA-3). The lowest ask itself is defined on its own methodology page.

## Edge cases

**Outlier filter with three or more marketplaces.** Compute a preliminary median of the current lowest asks. Reject a marketplace whose lowest ask is below 0.5 times or above 2.0 times that median.

**Outlier filter with fewer than three marketplaces.** When exactly two lowest asks are more than 3.0 times apart, reject the higher one. Also reject a lowest ask above 2.0 times the previous daily close, unless two marketplaces agree on it.

**Hold on large moves.** If the reference price moves more than 50 percent from the previous hourly value, the previous value is kept until two consecutive hourly calculations confirm the move. A variant under hold is excluded from movers.

**Low confidence.** With one or two eligible marketplaces, the reference price carries a low-confidence badge.

**No eligible marketplace.** With no eligible marketplace there is no reference price.

**Timing.** The reference price is recalculated every 5 minutes. The daily close is the last value before 00:00 Coordinated Universal Time.

## Worked example

Illustrative example: five marketplaces show these lowest asks for one variant, 30.10, 31.00, 31.20, 31.90 and 70.00 dollars. The preliminary median is 31.20 dollars. Twice that median is 62.40 dollars, so the last ask, 70.00 dollars, is rejected. The four remaining asks have an even count, so the reference price is the mean of the two middle values, 31.00 and 31.20 dollars, which is 31.10 dollars.

## Change log

Thresholds can change; every change is listed in the change log.

- 2026-12-22: With two marketplaces far apart, the lower ask counts. An ask below the previous daily close is no longer rejected when fewer than three marketplaces have a price.
- 2026-12-18: First publication.

## Related metrics

The [lowest ask](/methodology/lowest-ask/) is the input the formula takes from each marketplace. The [spread](/methodology/spread/) shows the gap between the lowest ask and the highest bid. The [liquidity score](/methodology/liquidity-score/) shows how many marketplaces and listings stand behind a price.
