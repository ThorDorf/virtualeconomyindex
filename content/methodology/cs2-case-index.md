---
title: "VEI CS2 Case Index: methodology"  # H1 of the page, 31 characters
slug: "cs2-case-index"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How the VEI CS2 Case Index works: equal weights for eligible Counter-Strike 2 cases, monthly rebalancing, daily close at 00:00 Coordinated Universal Time."  # 120 to 155 characters
type: methodology  # content type of this template
status: draft  # draft until the review pass (CNT-066) sets published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-18  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: cs2-case-index  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The VEI CS2 Case Index is a chain-linked index of every eligible Counter-Strike 2 weapon case, weighted equally and rebalanced once a month.

## Formula

Between two rebalances the value of the index is:

`Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )`

- `Index(t)` is the value of the index at time t.
- `r` is the last rebalance.
- `Index(r)` is the value of the index at the last rebalance.
- `Σ` is the sum over all constituents i.
- `w_i` is the weight of constituent i, fixed at the last rebalance.
- `P_i(t)` is the reference price of constituent i at time t.
- `P_i(r)` is the reference price of constituent i at the last rebalance.

For this index every constituent has the same weight: `w_i` is 1 divided by the number of constituents at the last rebalance. The weights are reset at each monthly rebalance. A case that qualifies after a rebalance enters the index at the first rebalance after it qualifies, and not before.

The reference price of each case is the median of the lowest asks across marketplaces with a current price; see [reference price](/methodology/reference-price/). The first value is exactly 1,000.00 on the base date. The current value of the index is {{index-value:cs2-case-index}}.

## Inputs and sources

The inputs are the reference prices of the constituent cases, taken from the marketplaces listed on the [data sources page](/methodology/data-sources/).

A constituent is a weapon case with at least 3 eligible marketplaces and 14 days of history. Sticker capsules, Souvenir packages, graffiti boxes and music kit boxes are not weapon cases and are never constituents. The constituents at the latest rebalance are listed here:

{{table:index-constituents:cs2-case-index:10}}

The shared calculation rules, the hourly value and the daily close are described on the [index rules page](/methodology/index-rules/). The index page is [VEI CS2 Case Index](/indexes/cs2-case-index/), and every case is listed on [the case pages](/cs2/cases/).

## Edge cases

- **A case that loses its reference price.** It keeps its last price for up to 7 days. After that it is removed, and its weight is spread pro rata over the remaining constituents at that day's close.
- **A case that does not yet qualify.** A case with fewer than 3 eligible marketplaces or fewer than 14 days of history is not a constituent until it qualifies, and it enters at the first rebalance after that.
- **Monthly rebalance.** The index is rebalanced on the first day of each month at 00:00 Coordinated Universal Time, using data up to the previous close.
- **Earlier dates.** No values are published for dates before the base date.

Thresholds can change; every change is listed in the change log.

## Worked example

Illustrative example: an index has four constituent cases, so each has a weight of 25 percent. At the last rebalance `Index(r)` is 1,000.00. Later the price ratios `P_i(t) ÷ P_i(r)` are 1.20, 0.90, 1.00 and 1.10.

The weighted sum is 0.25 × 1.20 + 0.25 × 0.90 + 0.25 × 1.00 + 0.25 × 1.10 = 0.25 × 4.20 = 1.05. The index value is 1,000.00 × 1.05 = 1,050.00. These numbers are round examples, not real data.

## Change log

- {{as-of}}: first publication.

Corrections to a published daily close are dated and listed on the [index rules page](/methodology/index-rules/).

## Related metrics

- [Index rules](/methodology/index-rules/): the rules shared by every index, including the hourly value, the daily close and the quality gate.
- [Reference price](/methodology/reference-price/): the median of the lowest asks across eligible marketplaces, which every constituent is priced with.
- [Case expected value](/methodology/case-expected-value/): the expected value of one case opening and its return on investment.
