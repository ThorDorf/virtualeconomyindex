---
title: "VEI CS2 Dream Loadout Index: methodology"
slug: "cs2-dream-loadout"
description: "How the VEI CS2 Dream Loadout Index works: one of each of six Counter-Strike 2 skins, from the AWP Dragon Lore to the Butterfly Knife Fade."
type: methodology
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: cs2-dream-loadout
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of the loadout many Counter-Strike 2 players dream of.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **AWP.** Dragon Lore, Field-Tested.
- **M4A4.** Howl, Field-Tested.
- **AK-47.** Fire Serpent, Field-Tested.
- **Desert Eagle.** Blaze, Factory New.
- **Knife.** Butterfly Knife, Fade, Factory New.
- **Gloves.** Sport Gloves, Pandora's Box, Field-Tested.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:cs2-dream-loadout}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each skin is its [reference price](/methodology/reference-price/) in dollars.

The line before the base date is what the same six cost on each day, from sales on CSFloat, brought to the level of our own prices.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **Rare patterns, stickers and low wear.** They can make one of these skins much dearer. The set holds the plain skin in the wear named above.

## Worked example

Illustrative example: the loadout cost 15,000 dollars on the base date and costs 15,600 dollars now. The index is 1,000 × 15,600 ÷ 15,000 = 1,040.00.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
