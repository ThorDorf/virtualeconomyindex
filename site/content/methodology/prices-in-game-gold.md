---
title: "How prices in game gold work"
working-title: ""
slug: "prices-in-game-gold"
description: "Items that are traded inside a game are priced in the currency of that game and never converted to dollars. See which price counts and what ages out."
type: methodology
status: published
game: all
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
metric: prices-in-game-gold
changelog:
  - date: 2026-12-22
    change: "First version"
related-tools: []
related-items: []
related-terms:
  - virtual-economy
  - spread
disclosure: none
---

Where players trade inside a game for its own currency, we show the price in that currency. We never convert it to dollars.

## Formula

```
Reference price = what a buyer pays on the exchange of the game now
```

What that is depends on what the exchange publishes:

- **Offers.** The lowest offer that is waiting.
- **Trades only.** The latest trade, or the last full hour of trades.
- **Several markets in one game.** The middle of their prices, as with [marketplaces](/methodology/reference-price/).

Each item page names its source and the time.

## Inputs and sources

The [data sources](/methodology/data-sources/) page lists where the prices of each open game come from. Days before we started come from the same source or from a public archive. Later days are our own daily closes.

## Edge cases

- **Old prices.** After 72 hours a price is no longer current, and only the graph shows it.
- **Odd trades.** With one exchange there is no second place to check a trade against, so a mistyped one is the price until the next.
- **No dollars.** Games of this kind do not allow their currency to be sold for money. The currency menu leaves these prices alone, and they are never part of a total in dollars.
- **Tax.** Prices are what the buyer pays. The seller receives less where the game takes a tax.

## Worked example

Illustrative example: a buyer paid 1,520 coins four minutes ago, and a seller accepted 1,480 ten minutes ago. The reference price is 1,520, the highest bid is 1,480 and the spread is 40.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Spread](/methodology/spread/)
- [Data freshness](/methodology/data-freshness/)
