---
title: "VEI FFXIV Mount Index: methodology"
slug: "ffxiv-mounts"
description: "How the VEI FFXIV Mount Index works: one of each of seven Final Fantasy XIV mounts sold on the market board."
type: methodology
status: published
game: ffxiv
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: ffxiv-mounts
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of seven Final Fantasy XIV mounts that can be bought on the market board.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **Whistles.** Ty'aitya, Night Pegasus, Barreltender, Duck-billed Porter and Interstellar Leafkin.
- **The others.** The Yan Horn and the Royal Magicked Carpet.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:ffxiv-mounts}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each mount is its [reference price](/methodology/reference-price/) in gil.

The line before the base date is what the same set cost on each day, from the sales that Universalis records, brought to the level of our own prices.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **Mounts that are not in the set.** Most mounts cannot be sold. Those that sell less than about twice a day are left out, because one sale would move the index.

## Worked example

Illustrative example: the seven mounts cost 120 million gil on the base date and cost 125 million gil now. The index is 1,000 × 125 ÷ 120 = 1,041.67.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
