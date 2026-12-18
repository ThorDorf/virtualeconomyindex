---
title: "Lowest ask: methodology"  # H1 of the page; the task fixes the metric name, shorter than 30 characters
slug: "lowest-ask"
description: "How virtualeconomyindex.com finds the lowest ask for a Counter-Strike 2 item: the cheapest current listing across eligible marketplaces, before buyer fees."  # 120 to 155 characters
type: methodology
status: draft  # only CNT-066 sets published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
metric: lowest-ask
changelog:
  - date: 2026-12-18
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

The lowest ask is the cheapest price at which a Counter-Strike 2 variant is currently listed for sale on any eligible marketplace, before buyer fees, and it always names the marketplace that lists it.

## Formula

`lowest ask = minimum of the lowest listing price of each eligible marketplace`

Each marketplace contributes one number: the price of its cheapest current listing of the variant. We take the smallest of those numbers and show it in United States dollars together with the name of the marketplace and the time we observed it. The price is the one the seller asks, without buyer fees.

## Inputs and sources

The input is the lowest listing price that each connected marketplace reports for a variant, with the time we last confirmed it. A marketplace is eligible for a variant when its connector is enabled, its price is current (confirmed within 6 hours), it has at least 1 listing, and the outlier filter does not reject it. The outlier filter compares each marketplace with the median of all current lowest asks. With at least 3 marketplaces present, a price below 0.5 times or above 2.0 times that median is rejected. Prices confirmed 6 to 72 hours ago are stale and are left out of every derived metric. Thresholds can change; every change is listed in the change log. The full list of sources is on the [data sources page](/methodology/data-sources/).

## Edge cases

- **Buyer fee.** When a marketplace adds a buyer fee on top of the listed price, its row is labelled so, and the figure is still the listed price without that fee.
- **No eligible marketplace.** The value is shown as `—`.
- **One marketplace.** The lowest ask is that marketplace's price, and the name beside it says so.

## Worked example

Illustrative example: three eligible marketplaces list the same variant at 31.20, 32.50 and 33.90 dollars. The lowest ask is 31.20 dollars, and the page names the marketplace that lists it. If a fourth marketplace listed the variant at 3.00 dollars, the outlier filter would reject that price because it is below 0.5 times the median, and the lowest ask would stay at 31.20 dollars.

## Change log

The first publication of this page is listed in the change log of the front matter. Every later change to the formula or to a threshold is added there with its date.

## Related metrics

- [Highest bid](/methodology/highest-bid/), the best price a buyer currently offers.
- [Spread](/methodology/spread/), the gap between the lowest ask and the highest bid.
- [Reference price](/methodology/reference-price/), the median of the lowest asks.
