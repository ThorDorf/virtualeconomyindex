---
title: "VEI Prime Warframes Index: methodology"
slug: "warframe-prime-warframes"
description: "How the VEI Prime Warframes Index works: one full set of each of ten Prime Warframes, at the lowest sell orders on warframe.market."
type: methodology
status: published
game: warframe
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: warframe-prime-warframes
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of ten Prime Warframes that players buy from each other every day.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **One set each.** Gauss, Khora, Mesa, Nova, Revenant, Rhino, Saryn, Volt, Wisp and Wukong Prime.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:warframe-prime-warframes}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each set is its [reference price](/methodology/reference-price/) in platinum.

The line before the base date is what the same ten cost on each day, from the trades relics.run records, brought to the level of our own prices.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **Sets and parts.** The index holds the full set. The four parts bought one by one can cost less or more.
- **The Vault.** When a Prime Warframe comes back from the Vault its price usually falls, and the index falls with it.

## Worked example

Illustrative example: the ten sets cost 500 platinum on the base date and cost 520 platinum now. The index is 1,000 × 520 ÷ 500 = 1,040.00.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
