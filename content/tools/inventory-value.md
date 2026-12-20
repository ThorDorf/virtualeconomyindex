---
title: "CS2 Inventory Value Calculator (Steam)"
working-title: ""
slug: "inventory-value"
description: "Value a public Counter-Strike 2 Steam inventory at reference prices, with the top items and the value by category. No sign-in needed."
type: tool
status: published
game: cs2
author: editorial-team
reviewer: founder
reviewed: 2026-12-20
published: 2026-12-20
updated: 2026-12-20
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

This calculator values a Counter-Strike 2 inventory on Steam. Enter a Steam profile address or a 17-digit Steam identifier, and it shows the total value at reference prices, the number of items, how many are priced, the ten most valuable items and the value by category. Only public inventories can be read. No sign-in is needed.

## How it works

The calculator resolves the profile to its Steam identifier, reads the public Counter-Strike 2 inventory, matches each item to a variant by market name and values it at its reference price.

Each profile is fetched at most once an hour, and the result is cached. A visitor may look up at most 5 profiles an hour.

A new lookup is queued. The fetch runs at the next scheduled job call, so a result usually takes up to 5 minutes. The page says so and refreshes itself every 15 seconds. This refresh works without JavaScript.

The page shows one of these states:

- **Queued:** the lookup is waiting for its fetch.
- **Done:** the result, with the total value, the item count, the priced and unpriced counts, the top 10 items, the value by category, the 24 hour and 7 day change of the same holdings, and a table of every holding with its quantity, reference price, total and 7 day change.
- **Private inventory:** the inventory is not public. The page explains how to make it public.
- **Not found:** no Steam profile matches the address.
- **Steam unavailable:** the lookup is retried later. If an earlier result exists, the page shows it with its date.

Items without a reference price are counted as unpriced and are not part of the total.

Privacy: only public inventories are read. The result for a visitor who is not signed in is stored for 24 hours and can be reached only through an unguessable result link. The link holds a token, not the profile.

## Worked example

Illustrative example: an inventory holds two cases at $0.90 each, one skin at $31.20 and one sticker without a price. The total is 2 × $0.90 + $31.20 = $33.00. The inventory has 4 items: 3 are priced and 1 is unpriced.

## Questions and answers

### Why is one of my items not in the total?

The calculator has no reference price for it. Unpriced items are counted separately and are not added to the total.

### Why does my result not appear at once?

A new lookup waits for the next scheduled fetch, which usually happens within 5 minutes. The page refreshes itself until the result is ready.

### Why does the page say my inventory is private?

Only public inventories can be read. To use the calculator, change the inventory privacy setting in Steam to public, then look it up again.

### How long is my result kept?

For a visitor who is not signed in, the result is kept for 24 hours and is reachable only through its result link.
