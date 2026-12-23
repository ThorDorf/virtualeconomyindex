---
title: "VEI Warframe 100: methodology"
working-title: ""
slug: "warframe-100"
description: "How the VEI Warframe 100 is calculated: the 100 Warframe items with the most platinum traded, weights capped at 5 percent and a monthly rebalance."
type: methodology
status: draft
game: warframe
author: editorial-team
reviewer: ""
reviewed: ""
published: 
updated: 
machine-assisted: true
metric: warframe-100
changelog:
  - date: 2026-12-22
    change: "First version"
related-tools: []
related-items: []
related-terms:
  - index
disclosure: none
---

The VEI Warframe 100 is an index of the 100 Warframe items players spend the most platinum on at warframe.market, weighted by that traded value and calculated from prices in platinum.

The last daily close is {{index-value:warframe-100}}, and the base date is {{index-base-date:warframe-100}}.

## Formula

Between two rebalances the value of the index is:

`Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )`

- `Index(t)` is the value of the index at time t.
- `r` is the last rebalance.
- `w_i` is the weight of constituent i, fixed at the last rebalance.
- `P_i` is the price of constituent i, the lowest sell order of a player who is online.

The first value is exactly 1,000.00 on the base date. The value is recalculated hourly, and the daily close is the 00:00 Coordinated Universal Time value.

The rules are:

- **Traded value.** The average platinum spent on an item per day over the last 30 days: for each day, the average price of the closed trades multiplied by the number of units. A day without trades counts as zero.
- **Eligibility.** Trades on at least 25 of the last 30 days and at least 330 daily prices in the last year.
- **Selection.** The top 100 by traded value. Each rank of a mod or an arcane counts as an item of its own.
- **Weights.** Proportional to traded value, capped at 5 percent for each constituent. The excess is redistributed pro rata until no weight exceeds the cap.
- **Rebalancing.** On the first day of each month at 00:00, using data up to the previous close.

The formula and the daily close are those of the [index rules](/methodology/index-rules/), with two differences: one market is enough for a close, and calculated values are shown for days before the base date. The live index is on the [index page](/indexes/warframe-100/).

## Inputs and sources

Prices are read from [warframe.market](https://warframe.market/), a few items at a time, so each one is a few hours old at most. The number of trades and the prices before our first observation come from [relics.run](https://relics.run/), which keeps the daily figures of warframe.market. They count the trades that players marked as closed there. Trades agreed in the chat of the game are missing.

Values before the base date are calculated with the constituents and weights of the first selection. Because the items were chosen afterwards, those earlier values describe today's leading items and not the market as it was seen at the time.

The ten largest current constituents:

{{table:index-constituents:warframe-100:10}}

## Edge cases

- **An item without a new price.** It keeps its last price for up to 7 days. After that it is removed, and its weight is spread pro rata over the others at that day's close.
- **New items.** An item released less than a year ago is not eligible, however much it is traded.
- **Sets and parts.** A set and its parts are separate items and can both be in the index.
- **No conversion.** The index follows prices in platinum. What platinum costs in real money plays no part.

## Worked example

Illustrative example: an index has two constituents with weights of 60 and 40 percent and stands at 1,000.00 at the rebalance. The first rises from 50 to 55 platinum, the second falls from 200 to 190 platinum. The price ratios are 1.10 and 0.95, and the weighted sum is 0.60 × 1.10 + 0.40 × 0.95 = 1.04. The index is 1,040.00. The size of a price plays no part, only its change does.

## Change log

Each change and dated correction is listed here with its date and reason.

## Related metrics

- [Index rules](/methodology/index-rules/): the rules shared by every index.
- [Spread](/methodology/spread/): the difference between the lowest sell offer and the highest buy order.
