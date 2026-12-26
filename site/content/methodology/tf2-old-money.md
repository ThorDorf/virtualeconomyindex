---
title: "VEI TF2 Old Money Index: methodology"
slug: "tf2-old-money"
description: "How the VEI TF2 Old Money Index works: one of each of four Team Fortress 2 items that players once used as money, at the median of the lowest asks across marketplaces."
type: methodology
status: published
game: tf2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: tf2-old-money
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

Before most trading in Team Fortress 2 was counted in keys alone, large trades were counted in hats. This index is the cost of one of each of the four items that served as money.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **Key.** Mann Co. Supply Crate Key.
- **Hats.** Bill's Hat and Max's Severed Head.
- **Earbuds.** The white earphones that came with the Mac version of the game.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:tf2-old-money}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each item is its [reference price](/methodology/reference-price/) in dollars.

The line before the base date is what the same set cost on each day, from the median sale of the day on the Steam Community Market, brought to the level of our own prices.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **One item is most of the cost.** Max's Severed Head costs more than the other three together, so it moves the index most.

## Worked example

Illustrative example: the set cost 75 dollars on the base date and costs 78 dollars now. The index is 1,000 × 78 ÷ 75 = 1,040.00.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
