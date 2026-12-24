---
title: "VEI Albion Mount Index: methodology"
slug: "albion-mounts"
description: "How the VEI Albion Mount Index works: one of each of eight Albion Online mounts, at the median of the lowest offers in the cities."
type: methodology
status: published
game: albion
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: albion-mounts
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of a stable of eight Albion Online mounts, from the horse everyone starts with to the Elder's ox.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **Horses.** Adept's, Master's and Elder's Riding Horse.
- **For loads.** Elder's Transport Ox.
- **For speed.** Adept's Giant Stag, Moose, Direwolf and Saddled Swamp Dragon.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:albion-mounts}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each mount is its [reference price](/methodology/reference-price/) in silver.

The line before the base date is what the same eight cost on each day, from the trades that players upload to the Albion Online Data Project.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **The server.** The prices are those of the European server.
- **The dearest two.** The Elder's horse and ox are most of the cost, so they move the index most.

## Worked example

Illustrative example: the stable cost 6.0 million silver on the base date and costs 6.3 million silver now. The index is 1,000 × 6.3 ÷ 6.0 = 1,050.00.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
