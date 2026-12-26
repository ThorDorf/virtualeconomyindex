---
title: "VEI Rust Blackout Index: methodology"
slug: "rust-full-blackout"
description: "How the VEI Rust Blackout Index works: one of each of the seven pieces of a full Blackout kit in Rust, at the median of the lowest asks across marketplaces."
type: methodology
status: published
game: rust
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: rust-full-blackout
changelog:
  - date: 2026-12-23
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This index is the cost of dressing one Rust player in black from head to toe: the full Blackout kit.

## Formula

```
Index(t) = 1,000 × cost of the set at t ÷ cost of the set on the base date
```

The set holds:

- **Head.** Facemask.
- **Chest.** Chestplate over the Hoodie.
- **Legs.** Kilt over the Pants.
- **Hands and feet.** Roadsign Gloves and Boots.

The index is exactly 1,000.00 on its base date. The base date is {{index-base-date:rust-full-blackout}}. The daily close, the monthly check and what happens when a price is missing are in the [index rules](/methodology/index-rules/).

## Inputs and sources

The price of each piece is its [reference price](/methodology/reference-price/) in dollars.

The line before the base date is what the same set cost on each day, from the median sale of the day on the Steam Community Market, brought to the level of our own prices.

## Edge cases

- **A strange price.** A price more than 25 percent away from the closes before it waits for a second day.
- **Blackout pieces that are not in the kit.** The set holds what one player can wear at the same time. Other Blackout skins, such as the Vest and the weapons, are left out.
- **Whiteout.** The same seven pieces in the other colour have [an index of their own](/indexes/rust-full-whiteout/).

## Worked example

Illustrative example: the kit cost 75 dollars on the base date and costs 78 dollars now. The index is 1,000 × 78 ÷ 75 = 1,040.00.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Index rules](/methodology/index-rules/)
