---
title: "VEI PoE Currency Index: methodology"
working-title: ""
slug: "poe-currency"
description: "How the VEI PoE Currency Index is calculated: ten well-known orbs of Path of Exile with equal weights, priced in Chaos Orbs and rebalanced every month."
type: methodology
status: draft
game: poe
author: editorial-team
reviewer: ""
reviewed: ""
published: 
updated: 
machine-assisted: true
metric: poe-currency
changelog:
  - date: 2026-12-22
    change: "First version"
related-tools: []
related-items: []
related-terms:
  - index
  - chaos-orb
  - challenge-league
disclosure: none
---

The VEI PoE Currency Index follows ten well-known orbs of Path of Exile with equal weights, calculated from prices in Chaos Orbs in the current challenge league.

The last daily close is {{index-value:poe-currency}}, and the base date is {{index-base-date:poe-currency}}.

## Formula

Between two rebalances the value of the index is:

`Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )`

- `Index(t)` is the value of the index at time t.
- `r` is the last rebalance.
- `w_i` is the weight of constituent i, 10 percent at each rebalance.
- `P_i` is the reference price of constituent i in Chaos Orbs.

The first value is exactly 1,000.00 on the base date. The value is recalculated hourly, and the daily close is the 00:00 Coordinated Universal Time value.

The basket is fixed and does not follow trading volume: Divine Orb, Exalted Orb, Mirror of Kalandra, Vaal Orb, Orb of Alchemy, Gemcutter's Prism, Orb of Annulment, Orb of Regret, Regal Orb and Orb of Fusing. On the first day of each month every weight is set back to 10 percent.

The formula and the daily close are those of the [index rules](/methodology/index-rules/), with one difference: one exchange is enough for a close. The live index is on the [index page](/indexes/poe-currency/).

## What it tells you

The unit is the [Chaos Orb](/glossary/chaos-orb/), so the index shows how other orbs move against it. If it rises, the ten orbs became more expensive on average, or, seen from the other side, a Chaos Orb buys less.

## Inputs and sources

Prices are averages of the trades published hourly by the maker of the game ([source](https://www.pathofexile.com/developer/docs/reference)). How we calculate them is described in [How we measure Path of Exile prices](/learn/how-we-measure-path-of-exile-prices/).

## Edge cases

- **An orb without a new price.** It keeps its last price for up to 7 days. After that it is removed, and its weight is spread over the others at that day's close.
- **An incomplete basket.** The index has no first value until all ten orbs have a price.
- **A new league.** Prices of two leagues are not comparable. When a new [challenge league](/glossary/challenge-league/) starts, the index starts again at a new base date, and this page says so in its change log.

## Worked example

Illustrative example with two orbs instead of ten, 50 percent each, and an index of 1,000.00 at the rebalance. The first rises from 200 to 240 Chaos Orbs, the second falls from 0.50 to 0.45. The ratios are 1.20 and 0.90, and the weighted sum is 0.50 × 1.20 + 0.50 × 0.90 = 1.05. The index is 1,050.00.

## Change log

Each change and dated correction is listed here with its date and reason.

## Related metrics

- [Prices in game gold](/methodology/prices-in-game-gold/): why these prices are never converted.
- [Index rules](/methodology/index-rules/): the rules shared by every index.
