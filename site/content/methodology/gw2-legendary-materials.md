---
title: "VEI GW2 Legendary Materials Index: methodology"
slug: "gw2-legendary-materials"
description: "How the VEI GW2 Legendary Materials Index works: 250 of each of eight tier 6 materials, the Gift of Might and the Gift of Magic, at trading post prices."
type: methodology
status: published
game: gw2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: gw2-legendary-materials
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of a fixed shopping list: the fine tier 6 materials of a first generation legendary weapon in Guild Wars 2.

## Formula

```
Index(t) = 1,000 × cost of the list at t ÷ cost of the list on the base date
```

The list holds 250 of each:

- **[Gift of Might](https://wiki.guildwars2.com/wiki/Gift_of_Might).** Vicious Fang, Armored Scale, Vicious Claw and Ancient Bone.
- **[Gift of Magic](https://wiki.guildwars2.com/wiki/Gift_of_Magic).** Vial of Powerful Blood, Powerful Venom Sac, Elaborate Totem and Pile of Crystalline Dust.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:gw2-legendary-materials}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The lowest sell offers on the trading post, from the official Guild Wars 2 interface, in the coins of the game.

The line before the base date is what the same list cost on each day, from imported price history.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **The rest of the weapon.** A legendary weapon needs much more, such as a precursor, ectoplasm and mystic coins. They are not in the list.
- **Large orders.** The cost is the lowest offer times 250. Whoever buys it all at once can pay more.

## Worked example

Illustrative example: the list cost 400 gold on the base date and costs 440 gold now. The index is 1,000 × 440 ÷ 400 = 1,100.00.

## Related metrics

- [Prices in game gold](/methodology/prices-in-game-gold/)
- [Index rules](/methodology/index-rules/)
