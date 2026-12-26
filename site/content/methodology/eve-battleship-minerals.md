---
title: "VEI EVE Battleship Minerals Index: methodology"
slug: "eve-battleship-minerals"
description: "How the VEI EVE Battleship Minerals Index works: the seven minerals that one Tech I battleship takes, at the lowest sell orders in Jita, in ISK."
type: methodology
status: published
game: eve
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: eve-battleship-minerals
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of the minerals of one battleship. A Raven, a Megathron, an Armageddon and a Dominix all take the same amounts.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The list holds:

- 5,200,000 Tritanium
- 2,600,000 Pyerite
- 390,000 Mexallon
- 130,000 Isogen
- 15,600 Nocxium
- 3,900 Zydrine
- 1,950 Megacyte

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:eve-battleship-minerals}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The amounts are those of a blueprint that has not been researched, from the game's own data. The prices are the lowest sell orders in Jita, from the EVE Swagger Interface of CCP Games.

The line before the base date is what the same list cost on each day, from the average price paid in the region of Jita.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **The rest of the ship.** The blueprint also takes a few manufactured parts, and a factory charges a fee. They are not in the list.
- **Large orders.** The cost is the lowest order times the amount. Whoever buys it all at once can pay more.

## Worked example

Illustrative example: the list cost 200 million ISK on the base date and costs 210 million now. The index is 1,000 × 210 ÷ 200 = 1,050.00.

## Related metrics

- [Prices in game gold](/methodology/prices-in-game-gold/)
- [Index rules](/methodology/index-rules/)
