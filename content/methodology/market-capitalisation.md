---
title: "Listed market capitalisation: methodology"
slug: "market-capitalisation"
description: "Listed market capitalisation multiplies a Counter-Strike 2 item's reference price by its listed supply. It measures listed supply, not total supply."
type: methodology
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
metric: market-capitalisation
changelog:
  - date: 2026-12-18
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

Listed market capitalisation is the value of a Counter-Strike 2 (CS2) item, calculated as its reference price multiplied by its listed supply. It measures listed supply, not all items in existence, because total supply is not available from permitted sources. The interface label for this figure is "Listed market capitalisation".

## Formula

For one variant of an item:

Listed market capitalisation of a variant = reference price × listed supply

- The reference price is the median of the lowest asks across eligible marketplaces, rounded to cents. See [Reference price](/methodology/reference-price/).
- Listed supply is the median of the daily listings total over the last 7 days.

The value of an item is the sum of the listed market capitalisation of its variants.

The value of the game is the sum of the listed market capitalisation over all variants with a reference price from at least 2 eligible marketplaces.

## Inputs and sources

- **Reference price.** Calculated from the lowest asks of eligible marketplaces only. Each marketplace is named on the item page with the time its price was observed.
- **Daily listings total.** The sum of the listed quantity across eligible marketplaces, recorded for each day. See [Volume and listings](/methodology/volume-and-listings/).
- **Eligible marketplace.** A marketplace whose connector is switched on, whose price is current, that has at least one listing and that passes the outlier filter. A price is current when it is recent enough under the rules of [Data freshness](/methodology/data-freshness/). A price that is stale is excluded from every metric.
- **Outlier filter.** When at least 3 marketplaces are present, a marketplace is rejected if its lowest ask is below 0.5 times or above 2.0 times the median of the lowest asks.

Thresholds can change; every change is listed in the change log.

The marketplaces that supply prices are listed on [Data sources](/methodology/data-sources/). The current listed market capitalisation of the game is {{market-capitalisation:cs2}}, observed at {{as-of}}.

## Edge cases

- **Items listed on two marketplaces.** An item listed on two marketplaces at once is counted twice, because the daily listings total adds the listings of every eligible marketplace. This is a known limit of the metric.
- **Thin reference prices.** A reference price from one or two eligible marketplaces carries the low-confidence badge. The game total leaves out every variant with a reference price from fewer than 2 eligible marketplaces.
- **No reference price.** A variant without a reference price has no result from the formula, so no value is shown for it.
- **Stale prices.** Prices that are stale are excluded from every metric, so they do not change the value.
- **Short-term listing spikes.** Listed supply is a median over 7 days. A single day with an unusual number of listings moves the figure only slightly, and a lasting change in listings reaches the figure over the whole week.
- **Price moves.** The value moves whenever the reference price moves, even when no item is traded.

## Worked example

Illustrative example: a variant has a reference price of 31.20 dollars and a listed supply of 1,250. Its listed market capitalisation is 31.20 × 1,250 = 39,000 dollars. The figure is a calculation with round numbers and does not describe any real item.

## Change log

- 2026-12-18: First publication.

## Related metrics

- [Reference price](/methodology/reference-price/): the price that the formula multiplies by listed supply.
- [Volume and listings](/methodology/volume-and-listings/): the daily listings total from which listed supply is calculated.
- [CS2 listed market capitalisation](/methodology/cs2-market-capitalisation/): the daily close of the value of the whole game, calculated with this formula.
