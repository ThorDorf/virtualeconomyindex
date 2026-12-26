---
title: "VEI RS3 Boss Weapons Index: methodology"
slug: "rs3-boss-weapons"
description: "How the VEI RS3 Boss Weapons Index works: one of each of eight tier 95 weapons in RuneScape 3, at Grand Exchange prices in gold pieces, closed once a day."
type: methodology
status: published
game: rs3
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: rs3-boss-weapons
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of eight tier 95 weapons in RuneScape 3, the ones players buy for the hardest bosses.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds one of each:

- **Melee.** Ek-ZekKil, Tumeken's Light, Dark Shard of Leng and Dark Sliver of Leng.
- **Ranged.** Bow of the Last Guardian.
- **Magic.** Fractured Staff of Armadyl and Roar of Awakening.
- **Necromancy.** Omni guard.

An expensive weapon counts for more than a cheap one, just as it does for the player who buys it.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:rs3-boss-weapons}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

Prices from the Grand Exchange, in gold pieces; see [prices in game gold](/methodology/prices-in-game-gold/).

The line before the base date is what the same eight weapons cost on each day, from imported price history. It goes back as far as all eight have a price.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **Other tier 95 weapons.** Some are not in the set, such as Ode to Deceit and weapons that cannot be traded.
- **New weapons.** The set stays the same when a better weapon is released. A change is made at the start of a month and listed on this page.
- **Partyhats and other rares.** They are not in the set. Days go by without a single trade, so their price says little about a day.

## Worked example

Illustrative example: the set cost 6.00 billion gold on the base date and costs 6.30 billion now. The index is 1,000 × 6.30 ÷ 6.00 = 1,050.00.

## Related metrics

- [Prices in game gold](/methodology/prices-in-game-gold/)
- [Index rules](/methodology/index-rules/)
