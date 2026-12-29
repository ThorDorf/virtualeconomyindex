---
title: "VEI OSRS Raid Gear Index: methodology"
slug: "osrs-raid-gear"
description: "How the VEI OSRS Raid Gear Index works: one of each of twelve pieces of the best raid gear in Old School RuneScape, at Grand Exchange prices in gold."
type: methodology
status: published
game: osrs
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: osrs-raid-gear
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of a fixed set of gear: what a player pays on the Grand Exchange for the three raid weapons and a full set of armour for each combat style.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds one of each:

- **Weapons.** Twisted bow, Scythe of Vitur (uncharged) and Tumeken's shadow (uncharged).
- **Melee.** Torva full helm, platebody and platelegs.
- **Ranged.** Masori mask, body and chaps, all fortified.
- **Magic.** Ancestral hat, robe top and robe bottom.

An expensive piece counts for more than a cheap one, just as it does for the player who buys it.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:osrs-raid-gear}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

Prices from the [RuneScape Wiki real-time prices](https://oldschool.runescape.wiki/w/RuneScape:Real-time_Prices), in gold pieces. The price is the latest instant-buy price; see [prices in game gold](/methodology/prices-in-game-gold/).

The line before the base date is what the same twelve pieces cost on each day, from the daily averages of the same source.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **New gear.** The set stays the same when better gear is released. A change is made at the start of a month and listed on this page.
- **Charges and jewellery.** Charges, amulets, capes and rings are not in the set.

## Worked example

Illustrative example: the set cost 4.00 billion gold on the base date and costs 4.20 billion now. The index is 1,000 × 4.20 ÷ 4.00 = 1,050.00.

## Related metrics

- [Prices in game gold](/methodology/prices-in-game-gold/)
- [Index rules](/methodology/index-rules/)
