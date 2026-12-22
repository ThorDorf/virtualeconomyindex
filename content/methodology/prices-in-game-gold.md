---
title: "Prices in game gold: methodology"
working-title: ""
slug: "prices-in-game-gold"
description: "Items of games with one official exchange are priced in the game's own currency and never converted. See which trade counts, how old it can be and why."
type: methodology
status: draft
game: osrs
author: editorial-team
reviewer: ""
reviewed: ""
published: 
updated: 
machine-assisted: true
metric: prices-in-game-gold
changelog:
  - date: 2026-12-22
    change: "First version"
related-tools: []
related-items: []
related-terms:
  - gold-piece
  - instant-buy-price
disclosure: none
---

A price in game gold is the latest price at which an item was bought on a game's own exchange, in the currency of that game and without any conversion to real money.

It applies to games in which one exchange run by the game handles the trade. Today those are Old School RuneScape and RuneScape 3. Both have a Grand Exchange and gold pieces, but they are separate games: the gold of one is worth nothing in the other, and we never compare the two.

## Formula

`Reference price = latest instant-buy price on the exchange`

- The **instant-buy price** is the price of the latest trade in which a buyer took an offer that was already posted.
- The **highest bid** is the latest instant-sell price, where a seller took an offer that was already posted.
- The **daily close** is the last reference price before 00:00 Coordinated Universal Time.

There is no median of marketplaces as in the [reference price](/methodology/reference-price/) of Counter-Strike 2, because there is only one exchange.

## Inputs and sources

Prices from the RuneScape Wiki real-time prices (sources: [Old School RuneScape](https://oldschool.runescape.wiki/w/RuneScape:Real-time_Prices), [RuneScape 3](https://runescape.wiki/w/RuneScape:Real-time_Prices)), read every five minutes for all items at once. The number of items traded over the last 24 hours comes from the same source.

History before our first observation is the daily average published by that source, for up to 365 days, imported once for 1,000 items in each game: those on our price lists, and then those with the most gold traded. All later days are our own daily closes.

## Edge cases

- **Old trades.** A trade older than 72 hours is not a current price. The page then shows no current price, and the last one is in the price history.
- **Sudden moves.** A trade far from the last daily close counts like any other. With one exchange there is no second place to check it against, so a mistyped trade is the price until the next one.
- **One source.** If the source cannot be reached, prices stop changing, and after 6 hours they are no longer shown as current. We never fill the gap from elsewhere.
- **No dollars.** Gold pieces are never converted, because the game permits no market where they are sold for money. The currency selector does not change these prices, and they are never part of a total in dollars.
- **Tax.** Prices are what the buyer pays. A seller on the Grand Exchange receives 2 percent less on most items.
- **Whole numbers.** Prices are shown as whole gold pieces, as in the game. Calculations use the unrounded values.

## Worked example

Illustrative example: the latest trades of an item are a buyer who paid 1,520 gold pieces four minutes ago and a seller who received 1,480 ten minutes ago. The reference price is 1,520 gp, the highest bid is 1,480 gp and the spread is 40 gp. If the last trade of the day at 23:58 is a buyer paying 1,505, the daily close is 1,505 gp.

## Change log

Each change and dated correction is listed here with its date and reason.

## Related metrics

- [VEI OSRS 100](/methodology/osrs-100/) and [VEI RS3 100](/methodology/rs3-100/): the indexes calculated from these prices.
- [Spread](/methodology/spread/): the difference between the two prices.
- [Data freshness](/methodology/data-freshness/): how the age of a price is shown.
