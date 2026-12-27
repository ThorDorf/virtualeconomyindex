---
title: "VEI Albion 100: methodology"
working-title: ""
slug: "albion-100"
description: "How the VEI Albion 100 is calculated: the 100 Albion Online items with the most silver traded, weights capped at 5 percent and a monthly rebalance."
type: methodology
status: draft
game: albion
author: editorial-team
reviewer: ""
reviewed: ""
published: 
updated: 
machine-assisted: true
metric: albion-100
changelog:
  - date: 2026-12-22
    change: "First version"
related-tools: []
related-items: []
related-terms:
  - index
  - albion-online-silver
disclosure: none
---

The VEI Albion 100 is an index of the 100 Albion Online items with the most silver traded, weighted by that traded value and calculated from prices in silver.

The last daily close is {{index-value:albion-100}}, and the base date is {{index-base-date:albion-100}}.

## Formula

Between two rebalances the value of the index is:

```
Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )
```

- `Index(t)` is the value of the index at time t.
- `r` is the last rebalance.
- `w_i` is the weight of constituent i, fixed at the last rebalance.
- `P_i` is the reference price of constituent i in silver.

The first value is exactly 1,000.00 on the base date. The value is recalculated hourly, and the daily close is the 00:00 Coordinated Universal Time value.

The rules are:

- **Traded value.** For each day, the middle of the average prices of the cities multiplied by the units sold in all of them, averaged over the last 30 days. A day without trades counts as zero.
- **Eligibility.** Trades on at least 25 of the last 30 days and at least 80 daily prices.
- **Selection.** The top 100 by traded value.
- **Weights.** Proportional to traded value, capped at 5 percent for each constituent. The excess is redistributed pro rata until no weight exceeds the cap.
- **Rebalancing.** On the first day of each month at 00:00, using data up to the previous close.

The formula and the daily close are those of the [index rules](/methodology/index-rules/). The live index is on the [index page](/indexes/albion-100/).

## Inputs and sources

Prices and trades come from the [Albion Online Data Project](https://www.albion-online-data.com/), where players share what they see on the market. The reference price is the median of the lowest sell orders for normal quality in seven cities of the European server. When that is more than one and a half times what players lately paid, it is what they paid. How we read them is described in [How we measure Albion Online prices](/learn/how-we-measure-albion-online-prices/).

Values before the base date are calculated from daily average prices in the seven cities, with the constituents and weights of the first selection. Because the items were chosen afterwards, those values describe today's leading items and not the market as it was seen at the time.

The ten largest current constituents:

{{table:index-constituents:albion-100:10}}

## Edge cases

- **An item without a new price.** It keeps its last price for up to 7 days. After that it is removed, and its weight is spread pro rata over the others at that day's close.
- **New items.** An item that came with a recent patch is not eligible until it has enough daily prices, however much it is traded.
- **Trades nobody reported.** The source counts the trades it hears of. An item that few players look at can be traded more than its figure says.
- **Enchantment.** Each enchantment level is a good of its own and can be a constituent by itself.
- **No conversion.** The index is in silver. A rise can mean that the items became more sought after or that silver became worth less.

## Worked example

Illustrative example: an index has two constituents with weights of 60 and 40 percent and stands at 1,000.00 at the rebalance. The first rises from 100 to 110 silver, the second falls from 2,000,000 to 1,900,000. The price ratios are 1.10 and 0.95, and the weighted sum is 0.60 × 1.10 + 0.40 × 0.95 = 1.04. The index is 1,040.00.

## Change log

Each change and dated correction is listed here with its date and reason.

## Related metrics

- [Reference price](/methodology/reference-price/): the median that the index uses.
- [Index rules](/methodology/index-rules/): the rules shared by every index.
