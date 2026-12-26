---
title: "VEI Pokémon Charizard Index: methodology"
slug: "pokemon-charizards"
description: "How the VEI Pokémon Charizard Index works: one of each of ten Charizard cards, from the Base Set to Paldean Fates."
type: methodology
status: published
game: pokemon
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: pokemon-charizards
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of ten Charizard cards, old and new.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **The nineties and 2000.** Charizard of the Base Set and Blaine's Charizard of Gym Challenge.
- **Sun and Moon.** The secret Charizard GX of Burning Shadows and the shiny one of Hidden Fates.
- **Sword and Shield.** Charizard V of Champion's Path, Charizard V of Brilliant Stars in the alternate art, the shiny Charizard VMAX of Shining Fates and the Celebrations reprint.
- **Scarlet and Violet.** Charizard ex of the 151 set and of Paldean Fates.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:pokemon-charizards}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each card is its [reference price](/methodology/reference-price/) in dollars.

The line before the base date is what the same set cost on each day, from the market price of TCGplayer, which follows real sales.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **Condition.** The price is that of a card in near mint condition. A graded card, or a worn one, costs something else.

## Worked example

Illustrative example: the ten cards cost 4,400 dollars on the base date and cost 4,500 dollars now. The index is 1,000 × 4,500 ÷ 4,400 = 1,022.73.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
