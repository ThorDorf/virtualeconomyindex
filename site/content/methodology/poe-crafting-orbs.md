---
title: "VEI Path of Exile Crafting Orbs Index: methodology"
slug: "poe-crafting-orbs"
description: "How the VEI Path of Exile Crafting Orbs Index works: a fixed purse of the dearest crafting orbs of Path of Exile, counted in Chaos Orbs."
type: methodology
status: published
game: poe
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: poe-crafting-orbs
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of a fixed purse of the orbs crafters pay most for, counted in Chaos Orbs.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The purse holds:

- **One each.** Fracturing Orb, Veiled Exalted Orb and Orb of Dominance.
- **Two.** Awakener's Orbs.
- **Five.** Divine Orbs.
- **A hundred.** Orbs of Annulment.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:poe-crafting-orbs}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each orb is its [reference price](/methodology/reference-price/) in Chaos Orbs.

The line before the base date is what the same purse cost on each day of the league, from the game's own currency exchange.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **It rises in most leagues.** Chaos Orbs lose value as a league grows older, so a purse counted in them costs more. A rise does not mean the orbs became scarcer.
- **A new league.** All prices start again when a league starts, and so does the index.

## Worked example

Illustrative example: the purse cost 7,300 Chaos Orbs on the base date and costs 7,700 Chaos Orbs now. The index is 1,000 × 7,700 ÷ 7,300 = 1,054.79.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
