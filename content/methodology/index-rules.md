---
title: "Index rules: methodology"  # 24 characters: the task fixes this title, shorter than the 30 to 60 of content/README.md section 2
slug: "index-rules"
description: "The rules every Virtual Economy Index index follows: chain-linked values, hourly updates, the daily close, monthly rebalancing and the quality gate."  # 120 to 155 characters
type: methodology
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-22
machine-assisted: true
metric: index-rules
changelog:
  - date: 2026-12-22
    change: "An index starts on the first day with its full constituent set instead of after 14 days of our own prices"
  - date: 2026-12-18
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

Every Counter-Strike 2 (CS2) index on virtualeconomyindex.com is a chain-linked weighted average of reference prices, set to exactly 1,000.00 on its base date, recalculated hourly, closed at 00:00 Coordinated Universal Time and rebalanced once a month.

## Formula

Between two rebalances the value of an index is:

`Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )`

- `Index(t)` is the value of the index at time t.
- `r` is the last rebalance.
- `Index(r)` is the value of the index at the last rebalance.
- `Σ` is the sum over all constituents i.
- `w_i` is the weight of constituent i, fixed at the last rebalance.
- `P_i(t)` is the reference price of constituent i at time t.
- `P_i(r)` is the reference price of constituent i at the last rebalance.

The reference price is the median of the lowest asks across marketplaces with a current price; see [reference price](/methodology/reference-price/). The first value is exactly 1,000.00 on the base date. The base date is the first day after a daily close at which the index has its full constituent set. Each index page shows its own base date. Values before it are what the first constituents were worth on each earlier day, calculated from imported price history.

## Inputs and sources

The only input is the reference price of each constituent, taken from the marketplaces listed on [data sources](/methodology/data-sources/). Each constituent list and weighting rule is on the page of the index: [VEI CS2 100](/methodology/cs2-100/), [VEI CS2 Case Index](/methodology/cs2-case-index/) and [CS2 listed market capitalisation](/methodology/cs2-market-capitalisation/). Prices that are stale or expired are not used.

The value is recalculated every hour. An hourly value is labelled "indicative". The daily close is the 00:00 Coordinated Universal Time value and uses the last valid observation of each constituent before 00:00.

Before a close becomes final it passes a quality gate:

- at least 90 percent of constituents are priced;
- at least 3 source marketplaces are live;
- the absolute daily change is below 8 percent.

A close that fails the gate is provisional until it is approved. Thresholds can change; every change is listed in the change log.

## Edge cases

- **Rebalancing.** Each index is rebalanced on the first day of each month at 00:00, using data up to the previous close. Weights are fixed again at that point and `Index(r)` becomes the value at that rebalance.
- **A constituent without a reference price.** It keeps its last price for up to 7 days. After that it is removed, and its weight is spread pro rata over the remaining constituents at that day's close.
- **Corrections.** A daily close is never revised except through a dated correction on this page. A close is never changed silently.
- **Earlier dates.** No values are published for dates before the base date.

## Worked example

Illustrative example: an index has three constituents with weights of 50, 30 and 20 percent, fixed at the last rebalance, when `Index(r)` was 1,000.00. The reference prices at the rebalance were $10.00, $20.00 and $50.00. Later the reference prices are $11.00, $19.00 and $55.00.

The price ratios `P_i(t) ÷ P_i(r)` are 1.10, 0.95 and 1.10. The weighted sum is 0.50 × 1.10 + 0.30 × 0.95 + 0.20 × 1.10 = 0.55 + 0.285 + 0.22 = 1.055. The index value is 1,000.00 × 1.055 = 1,055.00. These numbers are round examples, not real data.

## Change log

{{as-of}}: first publication

Corrections to a published close are added here with their date and reason.

## Related metrics

- [VEI CS2 100](/methodology/cs2-100/): the 100 largest weapon skins, knives and gloves by listed market capitalisation.
- [VEI CS2 Case Index](/methodology/cs2-case-index/): every weapon case with enough price history, weighted equally.
- [CS2 listed market capitalisation](/methodology/cs2-market-capitalisation/): the market capitalisation of CS2 items, based on listed supply.
