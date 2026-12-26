---
title: "VEI Path of Exile 2 Omens and Orbs Index: methodology"
slug: "poe2-omens-and-orbs"
description: "How the VEI Path of Exile 2 Omens and Orbs Index works: a fixed purse of omens and crafting orbs of Path of Exile 2, counted in Exalted Orbs."
type: methodology
status: published
game: poe2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: poe2-omens-and-orbs
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of a fixed purse of the omens and orbs crafters pay most for in Path of Exile 2, counted in Exalted Orbs.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The purse holds:

- **Omens, one each.** Sinistral Erasure, Dextral Annulment and Whittling.
- **One.** Fracturing Orb.
- **Three.** Divine Orbs.
- **Five.** Perfect Jeweller's Orbs.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:poe2-omens-and-orbs}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each orb is its [reference price](/methodology/reference-price/) in Exalted Orbs.

The line before the base date is what the same purse cost on each day of the league, from the game's own currency exchange.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **It rises in most leagues.** Exalted Orbs lose value as a league grows older, so a purse counted in them costs more. A rise does not mean the orbs became scarcer.
- **A new league.** All prices start again when a league starts, and so does the index.

## Worked example

Illustrative example: the purse cost 6,500 Exalted Orbs on the base date and costs 6,900 Exalted Orbs now. The index is 1,000 × 6,900 ÷ 6,500 = 1,061.54.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
