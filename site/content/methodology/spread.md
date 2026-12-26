---
title: "Spread: methodology"  # H1 of the page; the task fixes the metric name, shorter than 30 characters
slug: "spread"
description: "The spread is the gap between the lowest price at which an item is for sale and the highest price a buyer offers, as an amount and as a percentage."
type: methodology
status: published
game: all
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-23
machine-assisted: true
metric: spread
changelog:
  - date: 2026-12-18
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

The spread is the gap between the cheapest offer and the best bid. A narrow spread means that buyers and sellers nearly agree.

{{figure:spread}}

## Formula

```
Spread = lowest ask − highest bid

Spread percent = spread ÷ lowest ask × 100
```

## Inputs and sources

The current [lowest ask](/methodology/lowest-ask/) and [highest bid](/methodology/highest-bid/) of the same item. They may come from two marketplaces, so the spread describes the whole market.

## Edge cases

- **No bid or no ask.** There is no spread, and we show `—`.
- **Crossed market.** A bid above the lowest ask gives a negative spread. We show it as it is, with that label.

## Worked example

Illustrative example: the lowest ask is $31.20 and the highest bid $29.80. The spread is $1.40, or 4.5 percent.

## Related metrics

- [Lowest ask](/methodology/lowest-ask/)
- [Highest bid](/methodology/highest-bid/)
- [Liquidity score](/methodology/liquidity-score/)
