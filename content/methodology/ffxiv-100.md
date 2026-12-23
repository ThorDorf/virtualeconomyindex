---
title: "VEI FFXIV 100: methodology"
working-title: ""
slug: "ffxiv-100"
description: "How the VEI FFXIV 100 is calculated: the 100 Final Fantasy XIV items with the most gil traded, weights capped at 5 percent and a monthly rebalance."
type: methodology
status: draft
game: ffxiv
author: editorial-team
reviewer: ""
reviewed: ""
published: 
updated: 
machine-assisted: true
metric: ffxiv-100
changelog:
  - date: 2026-12-22
    change: "First version"
related-tools: []
related-items: []
related-terms:
  - index
  - gil
disclosure: none
---

The VEI FFXIV 100 is an index of the 100 Final Fantasy XIV items with the most gil traded, weighted by that traded value and calculated from prices in gil.

The last daily close is {{index-value:ffxiv-100}}, and the base date is {{index-base-date:ffxiv-100}}.

## Formula

Between two rebalances the value of the index is:

`Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )`

- `Index(t)` is the value of the index at time t.
- `r` is the last rebalance.
- `w_i` is the weight of constituent i, fixed at the last rebalance.
- `P_i` is the reference price of constituent i in gil.

The first value is exactly 1,000.00 on the base date. The value is recalculated hourly, and the daily close is the 00:00 Coordinated Universal Time value.

The rules are:

- **Constituents.** Normal quality and high quality of an item are separate, because they are sold separately. Both can be in the index.
- **Traded value.** For each day, the median price of all sales multiplied by the units sold, averaged over the last 30 days. A day without sales counts as zero. The sales are those of the data center Light.
- **Eligibility.** Sales on at least 25 of the last 30 days and at least 80 daily prices.
- **Selection.** The top 100 by traded value.
- **Weights.** Proportional to traded value, capped at 5 percent for each constituent. The excess is redistributed pro rata until no weight exceeds the cap.
- **Rebalancing.** On the first day of each month at 00:00, using data up to the previous close.

The formula and the daily close are those of the [index rules](/methodology/index-rules/). The live index is on the [index page](/indexes/ffxiv-100/).

## Inputs and sources

Prices and sales come from [Universalis](https://universalis.app/), to which players send what they see on the market board. The reference price is the median of the lowest offers in the data centers Aether, Light, Mana and Materia. How we read them is described in [How we measure Final Fantasy XIV prices](/learn/how-we-measure-final-fantasy-xiv-prices/).

Values before the base date are calculated from past sales in the data center Light, with the constituents and weights of the first selection. Because the items were chosen afterwards, those values describe today's leading items and not the market as it was seen at the time.

The ten largest current constituents:

{{table:index-constituents:ffxiv-100:10}}

## Edge cases

- **An item without a new price.** It keeps its last price for up to 7 days. After that it is removed, and its weight is spread pro rata over the others at that day's close.
- **New items.** An item that came with a recent patch is not eligible until it has enough daily prices, however much it is traded.
- **Sales nobody recorded.** The sales are those that players uploaded, so the true traded value is higher.
- **No conversion.** The index is in gil. A rise can mean that the items became more sought after or that gil became worth less.

## Worked example

Illustrative example: an index has two constituents with weights of 60 and 40 percent and stands at 1,000.00 at the rebalance. The first rises from 100 to 110 gil, the second falls from 2,000,000 to 1,900,000. The price ratios are 1.10 and 0.95, and the weighted sum is 0.60 × 1.10 + 0.40 × 0.95 = 1.04. The index is 1,040.00.

## Change log

Each change and dated correction is listed here with its date and reason.

## Related metrics

- [Reference price](/methodology/reference-price/): the median that the index uses.
- [Index rules](/methodology/index-rules/): the rules shared by every index.
