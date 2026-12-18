---
title: "Highest bid: methodology"  # H1 of the page; the task fixes the metric name, shorter than 30 characters
slug: "highest-bid"
description: "How virtualeconomyindex.com finds the highest bid for a Counter-Strike 2 item: the best current buy order across marketplaces that publish buy orders."  # 120 to 155 characters
type: methodology
status: draft  # only CNT-066 sets published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
metric: highest-bid
changelog:
  - date: 2026-12-18
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

The highest bid is the best price a buyer currently offers for a Counter-Strike 2 variant through a buy order, taken across the marketplaces that publish buy orders.

## Formula

`highest bid = maximum of the highest current buy order of each marketplace that publishes buy orders`

A buy order is an offer by a buyer to pay a stated price for a variant. Each marketplace that publishes buy orders contributes its best one. We take the largest of those numbers and show it in United States dollars with the name of the marketplace and the time we observed it. Where no marketplace publishes a buy order, the value is `—`.

## Inputs and sources

The input is the highest buy order that each connected marketplace reports for a variant, with the time we last confirmed it. Not every marketplace publishes buy orders, and a marketplace that does not is simply not part of this metric; it is not counted as a zero. The same freshness rule as for every metric applies: a price confirmed within 6 hours is current, and a price confirmed 6 to 72 hours ago is stale and excluded. Thresholds can change; every change is listed in the change log. Our collection rules and the sources themselves are described on the [data sources page](/methodology/data-sources/).

## Edge cases

- **No buy orders.** When no connected marketplace publishes a buy order for the variant, the value is `—`. We never estimate a bid.
- **Stale orders.** A buy order that is not current is excluded, even when it is higher.
- **One source.** When a single marketplace publishes buy orders, its best order is the highest bid, and its name is shown beside it.
- **Highest bid above the lowest ask.** This can happen when data from different marketplaces is combined. The [spread page](/methodology/spread/) explains how it is shown.

## Worked example

Illustrative example: two marketplaces publish buy orders for a variant, one at 28.40 dollars and one at 29.80 dollars. A third marketplace does not publish buy orders and is left out. The highest bid is 29.80 dollars, shown with the name of the marketplace that holds that order.

## Change log

The first publication of this page is listed in the change log of the front matter. Every later change to the formula or to a threshold is added there with its date.

## Related metrics

- [Lowest ask](/methodology/lowest-ask/), the cheapest current listing.
- [Spread](/methodology/spread/), the gap between the lowest ask and the highest bid.
- [Liquidity score](/methodology/liquidity-score/), which uses the spread as one input.
