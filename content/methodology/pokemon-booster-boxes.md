---
title: "VEI Pokémon Booster Box Index: methodology"
slug: "pokemon-booster-boxes"
description: "How the VEI Pokémon Booster Box Index works: one sealed booster box of each of nine Pokémon sets."
type: methodology
status: published
game: pokemon
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: pokemon-booster-boxes
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of nine sealed Pokémon booster boxes, the way many collectors save.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **Sword and Shield.** Chilling Reign, Evolving Skies, Fusion Strike, Brilliant Stars, Lost Origin and Silver Tempest.
- **Scarlet and Violet.** Paldea Evolved, Surging Sparks and Destined Rivals.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:pokemon-booster-boxes}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each box is its [reference price](/methodology/reference-price/) in dollars.

The line before the base date is what the same set cost on each day, from the market price of TCGplayer, which follows real sales.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **New sets.** A box that is still in the shops falls or rises with reprints. The set of boxes stays the same.

## Worked example

Illustrative example: the nine boxes cost 6,800 dollars on the base date and cost 6,900 dollars now. The index is 1,000 × 6,900 ÷ 6,800 = 1,014.71.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
