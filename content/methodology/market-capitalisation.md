---
title: "Listed market capitalisation: methodology"
slug: "market-capitalisation"
description: "Listed market capitalisation is the price of an item multiplied by how many are for sale. It measures what is on offer, not everything that exists."
type: methodology
status: published
game: all
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-23
machine-assisted: true
metric: market-capitalisation
changelog:
  - date: 2026-12-18
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

Listed market capitalisation says what everything on offer is worth. It counts what is for sale, not what exists, because nobody publishes how many of an item there are.

## Formula

```
Listed market capitalisation = reference price × listed supply
```

Listed supply is the median of the daily [listings](/methodology/volume-and-listings/) over the last 7 days. An item is the sum of its versions, and a game is the sum of its items.

## Inputs and sources

The [reference price](/methodology/reference-price/) and the listings of the same marketplaces. The total of a game with several marketplaces only counts items that at least two of them price.

## Edge cases

- **Listed twice.** An item offered on two marketplaces counts twice.
- **One odd day.** The median over 7 days keeps a single day from moving the figure much.
- **No reference price.** The item is left out.

## Worked example

Illustrative example: an item costs $31.20 and about 1,250 are for sale. Its listed market capitalisation is $39,000.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Volume and listings](/methodology/volume-and-listings/)
- [Index rules](/methodology/index-rules/)
