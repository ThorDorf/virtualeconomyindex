---
title: "VEI OSRS 100: methodology"
working-title: ""
slug: "osrs-100"
description: "How the VEI OSRS 100 is calculated: the 100 Old School RuneScape items with the most gold traded, weights capped at 5 percent and a monthly rebalance."
type: methodology
status: draft
game: osrs
author: editorial-team
reviewer: ""
reviewed: ""
published: 
updated: 
machine-assisted: true
metric: osrs-100
changelog:
  - date: 2026-12-22
    change: "First version"
related-tools: []
related-items: []
related-terms:
  - index
  - grand-exchange
disclosure: none
---

The VEI OSRS 100 is an index of the 100 Old School RuneScape items with the most gold traded on the Grand Exchange, weighted by that traded value and calculated from prices in gold pieces.

The last daily close is {{index-value:osrs-100}}, and the base date is {{index-base-date:osrs-100}}.

## Formula

Between two rebalances the value of the index is:

`Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )`

- `Index(t)` is the value of the index at time t.
- `r` is the last rebalance.
- `w_i` is the weight of constituent i, fixed at the last rebalance.
- `P_i` is the reference price of constituent i in gold pieces.

The first value is exactly 1,000.00 on the base date. The value is recalculated hourly, and the daily close is the 00:00 Coordinated Universal Time value.

The rules are:

- **Traded value.** The average gold traded in an item per day over the last 30 days: for each day, the instant-buy price at 23:50 Coordinated Universal Time multiplied by the number traded in the 24 hours before. For imported days it is the average price of the day. A day without trades counts as zero.
- **Eligibility.** Trades on at least 25 of the last 30 days and at least 330 daily prices in the last year.
- **Selection.** The top 100 by traded value.
- **Weights.** Proportional to traded value, capped at 5 percent for each constituent. The excess is redistributed pro rata until no weight exceeds the cap.
- **Rebalancing.** On the first day of each month at 00:00, using data up to the previous close.

The formula and the daily close are those of the [index rules](/methodology/index-rules/), with two differences: one exchange is enough for a close, and calculated values are shown for days before the base date. The live index is on the [index page](/indexes/osrs-100/).

## Inputs and sources

Prices and volumes: Prices from the RuneScape Wiki real-time prices ([source](https://oldschool.runescape.wiki/w/RuneScape:Real-time_Prices)). The price is the latest instant-buy price; see [prices in game gold](/methodology/prices-in-game-gold/).

Values before the base date are calculated from the daily averages the same source publishes, with the constituents and weights of the first selection. Because the items were chosen afterwards, those earlier values describe today's leading items and not the market as it was seen at the time.

The ten largest current constituents:

{{table:index-constituents:osrs-100:10}}

## Edge cases

- **An item without a new price.** It keeps its last price for up to 7 days. After that it is removed, and its weight is spread pro rata over the others at that day's close.
- **New items.** An item released less than a year ago is not eligible, however much it is traded.
- **Bonds.** Old School bonds are eligible like any other item.
- **No conversion.** The index is in gold pieces. A rise can mean that the items became more sought after or that gold became worth less.

## Worked example

Illustrative example: an index has two constituents with weights of 60 and 40 percent and stands at 1,000.00 at the rebalance. The first rises from 100 to 110 gold pieces, the second falls from 2,000,000 to 1,900,000. The price ratios are 1.10 and 0.95, and the weighted sum is 0.60 × 1.10 + 0.40 × 0.95 = 1.04. The index is 1,040.00. The size of a price plays no part, only its change does.

## Change log

Each change and dated correction is listed here with its date and reason.

## Related metrics

- [Prices in game gold](/methodology/prices-in-game-gold/): the price the index uses.
- [Index rules](/methodology/index-rules/): the rules shared by every index.
