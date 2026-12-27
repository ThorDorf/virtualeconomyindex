---
title: "VEI Dota 2 Arcana Index: methodology"
slug: "dota2-arcanas"
description: "How the VEI Dota 2 Arcana Index works: one of each of ten Dota 2 Arcanas that are bought every day, at the median of the lowest asks across marketplaces."
type: methodology
status: published
game: dota2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: dota2-arcanas
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of ten Arcanas, the rarest kind of Dota 2 hero item that can still be bought from other players.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds one of each:

- **Crystal Maiden.** Frost Avalanche.
- **Juggernaut.** Bladeform Legacy.
- **Legion Commander.** Inscribed Blades of Voth Domosh.
- **Lina.** Fiery Soul of the Slayer.
- **Ogre Magi.** Flockheart's Gamble.
- **Phantom Assassin.** Manifold Paradox.
- **Rubick.** The Magus Cypher.
- **Shadow Fiend.** Inscribed Demon Eater.
- **Terrorblade.** Fractal Horns of Inner Abysm.
- **Zeus.** Tempest Helm of the Thundergod.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:dota2-arcanas}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each Arcana is its [reference price](/methodology/reference-price/) in dollars.

The line before the base date is what the same ten cost on each day, from the median sale of the day on the Steam Community Market, brought to the level of our own prices.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **Arcanas that are not in the set.** Those of the Battle Pass cannot be sold. Those of Techies, Monkey King and Pudge can, but we do not have a year of daily sales for them.
- **Styles and gems.** The set holds the plain item. An unlocked style or a gem can make an Arcana dearer.

## Worked example

Illustrative example: the set cost 250 dollars on the base date and costs 230 dollars now. The index is 1,000 × 230 ÷ 250 = 920.00.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
