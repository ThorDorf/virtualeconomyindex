---
title: "VEI FFXIV Treasure Map Index: methodology"
slug: "ffxiv-treasure-maps"
description: "How the VEI FFXIV Treasure Map Index works: one of each of seven treasure maps in Final Fantasy XIV, at what players lately paid on the market board."
type: methodology
status: published
game: ffxiv
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: ffxiv-treasure-maps
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of seven treasure maps in Final Fantasy XIV, the ones players buy for an evening of digging.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **Heavensward.** Wyvernskin and Dragonskin.
- **Shadowbringers.** Zonureskin.
- **Endwalker.** Kumbhiraskin and Ophiotauroskin.
- **Dawntrail.** Loboskin and Br'aaxskin.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:ffxiv-treasure-maps}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each map is its [reference price](/methodology/reference-price/) in gil.

The line before the base date is what the same set cost on each day, from the sales that Universalis records, brought to the level of our own prices.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **One map a day.** A gatherer finds one map a day, so a rush for maps shows in the price at once.

## Worked example

Illustrative example: the seven maps cost 420,000 gil on the base date and cost 450,000 gil now. The index is 1,000 × 450 ÷ 420 = 1,071.43.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
