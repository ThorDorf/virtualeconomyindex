---
title: "CS2 Inventory Value Calculator (Steam)"
working-title: ""
slug: "inventory-value"
description: "Paste a Steam profile and see what its Counter-Strike 2 inventory is worth at current cross-market prices. Public inventories only, no sign-in needed."
type: tool
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-19
updated: 2026-12-23
machine-assisted: true
related-tools:
  - steam-fee-calculator
  - profit-calculator
related-items: []
related-terms:
  - reference-price
  - steam-community-market
  - lowest-ask
disclosure: none
---

This calculator values a Counter-Strike 2 inventory on Steam. Enter a Steam profile address or a 17-digit Steam identifier, and it shows the total value at reference prices, the most valuable items, the value by category and every item with its price. Only public inventories can be read. No sign-in is needed.

## How it works

You enter a Steam profile. We read its public Counter-Strike 2 inventory, look up each item by its market name and multiply the quantity by the reference price: the typical price across the marketplaces we compare. A profile is read at most once an hour.

The inventory is read while you wait, usually within a few seconds. We read one inventory at a time, so with several visitors at once the page asks you to wait and tries again by itself. This works without JavaScript. A visitor can value at most 5 profiles an hour.

When the inventory is private, the page explains how to make it public. When Steam does not answer, the page says so and you can try again later.

## Worked example

An inventory holds two cases at $0.90 each, one skin at $31.20 and one sticker without a price. The total is 2 × $0.90 + $31.20 = $33.00. It has 4 items: 3 with a price and 1 without.

## Questions and answers

### Does my inventory have to be public?

Yes. We never ask you to sign in, so we see what every visitor of your Steam profile sees. If the inventory is private, the page explains how to make it public.

### Which price do you use?

The reference price: the median of the lowest asks of the marketplaces we compare. It is what an item typically costs, not what you would receive after the fees of a sale.

### Do you store my inventory?

The result is kept for 24 hours so that its link works, and is then deleted. The link holds a random code, never your profile.

### Why are some items not priced?

Medals, coins and other items that cannot be sold have no price. Rare items can lack one when no marketplace we compare has an offer. They are counted, but not in the total.
