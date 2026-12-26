---
title: "Lowest ask: methodology"  # H1 of the page; the task fixes the metric name, shorter than 30 characters
slug: "lowest-ask"
description: "The lowest ask is the cheapest current offer for an item on any marketplace we follow, before buyer fees, always with the name of the marketplace."
type: methodology
status: published
game: all
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-23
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

The lowest ask is the cheapest price at which an item is for sale right now. The name of the marketplace always stands beside it.

## Formula

```
Lowest ask = smallest of the lowest prices of each eligible marketplace
```

It is the price the seller asks, before any fee for the buyer.

## Inputs and sources

Every marketplace we follow reports its cheapest offer. It counts when it was confirmed within 6 hours and passes the filter for odd prices of the [reference price](/methodology/reference-price/).

## Edge cases

- **Buyer fee.** If a marketplace adds one on top, its row says so.
- **One marketplace.** Its price is the lowest ask.
- **No current offer.** We show `—`.

## Worked example

Illustrative example: three marketplaces ask $31.20, $32.50 and $33.90, so the lowest ask is $31.20. A fourth asks $14.00. Everyone can buy it, so the lowest ask is now $14.00, and the other three, more than twice as high, are left out.

## Related metrics

- [Highest bid](/methodology/highest-bid/)
- [Spread](/methodology/spread/)
- [Reference price](/methodology/reference-price/)
