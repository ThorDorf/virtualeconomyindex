---
title: "VEI Pokémon Eevee Evolutions Index: methodology"
slug: "pokemon-eevee-evolutions"
description: "How the VEI Pokémon Eevee Evolutions Index works: one sought-after Pokémon card of each of Eevee's eight evolutions."
type: methodology
status: published
game: pokemon
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: pokemon-eevee-evolutions
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of one sought-after card of each of Eevee's eight evolutions.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **Evolving Skies, alternate art.** Umbreon, Sylveon, Leafeon and Glaceon VMAX.
- **Fusion Strike, alternate art.** Espeon VMAX.
- **Prismatic Evolutions.** Vaporeon, Jolteon and Flareon ex, the special illustration cards.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:pokemon-eevee-evolutions}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each card is its [reference price](/methodology/reference-price/) in dollars.

The line before the base date is what the same set cost on each day, from the market price of TCGplayer, which follows real sales.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **One card is more than half.** Umbreon costs more than the other seven together, so it moves the index most.
- **Condition.** The price is that of a card in near mint condition. A graded card, or a worn one, costs something else.

## Worked example

Illustrative example: the eight cards cost 3,800 dollars on the base date and cost 3,900 dollars now. The index is 1,000 × 3,900 ÷ 3,800 = 1,026.32.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
