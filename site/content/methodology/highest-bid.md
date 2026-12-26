---
title: "Highest bid: methodology"  # H1 of the page; the task fixes the metric name, shorter than 30 characters
slug: "highest-bid"
description: "The highest bid is the most a buyer offers for an item right now, taken from the marketplaces that publish buy orders. We never estimate a bid."
type: methodology
status: published
game: all
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-23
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

The highest bid is the most a buyer offers for an item right now.

## Formula

```
Highest bid = largest current buy order across marketplaces that publish them
```

## Inputs and sources

Many marketplaces do not publish buy orders. They are left out, not counted as zero. A bid counts for 6 hours after we last saw it.

On some exchanges inside a game, the latest price at which a seller took a waiting offer stands in for the bid.

## Edge cases

- **No buy orders.** We show `—` and never estimate a bid.
- **Bid above the lowest ask.** That can happen between two marketplaces. The [spread](/methodology/spread/) is then negative.

## Worked example

Illustrative example: one marketplace has a buy order at $28.40, another at $29.80, and a third publishes none. The highest bid is $29.80.

## Related metrics

- [Lowest ask](/methodology/lowest-ask/)
- [Spread](/methodology/spread/)
- [Liquidity score](/methodology/liquidity-score/)
