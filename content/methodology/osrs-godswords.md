---
title: "VEI OSRS Godswords Index: methodology"
slug: "osrs-godswords"
description: "How the VEI OSRS Godswords Index works: one of each of the five godswords of Old School RuneScape, at Grand Exchange prices."
type: methodology
status: published
game: osrs
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: osrs-godswords
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of all five godswords of Old School RuneScape.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **God Wars Dungeon.** Armadyl, Bandos, Saradomin and Zamorak godsword.
- **Nex.** Ancient godsword.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:osrs-godswords}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each sword is its [reference price](/methodology/reference-price/) in coins.

The line before the base date is what the same five cost on each day, from the daily averages of the Grand Exchange.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **Ornament kits.** A godsword with an ornament kit is another item and is left out.

## Worked example

Illustrative example: the set cost 84 million coins on the base date and costs 88 million coins now. The index is 1,000 × 88 ÷ 84 = 1,047.62.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
