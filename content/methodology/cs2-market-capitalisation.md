---
title: "CS2 listed market capitalisation: methodology"
slug: "cs2-market-capitalisation"
description: "The CS2 listed market capitalisation adds up the value of listed Counter-Strike 2 items in dollars. It measures listed supply, not every item in existence."
type: methodology
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-23
machine-assisted: true
metric: cs2-market-capitalisation
changelog:
  - date: 2026-12-18
    change: "First publication"
  - date: 2026-12-23
    change: "A change is shown only between days that counted the same things. The close of 22 December 2026, the opening evening, had counted a part of the listings and was removed."
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

The CS2 listed market capitalisation is the value of all Counter-Strike 2 (CS2) items listed for sale, added up across the game and stated in dollars. It measures listed supply, so it is not an estimate of every item in existence. It is the game-level figure of the [market capitalisation](/methodology/market-capitalisation/) metric. It is not rebased, and it is published as an hourly value and a daily close at 00:00 Coordinated Universal Time, on the [CS2 listed market capitalisation index](/indexes/cs2-market-capitalisation/) page.

## Formula

For one variant of an item:

Listed market capitalisation of a variant = reference price × listed supply

For the game:

CS2 listed market capitalisation = sum of the listed market capitalisation of every variant with a reference price from at least 2 eligible marketplaces

- The reference price is the median of the lowest asks across eligible marketplaces, rounded to cents. With an even count, it is the mean of the two middle values.
- Listed supply is the median of the daily listings total over the last 7 days.

Variants with a reference price from fewer than 2 eligible marketplaces are left out of the game figure.

## Inputs and sources

- **Reference price.** Calculated from the lowest asks of eligible marketplaces only. Steam Community Market counts as one marketplace. See [Reference price](/methodology/reference-price/).
- **Daily listings total.** The sum of the listed quantity across eligible marketplaces, recorded for each day. See [Volume and listings](/methodology/volume-and-listings/).
- **Eligible marketplace.** A marketplace whose connector is switched on, whose price is current, that has at least one listing and that passes the outlier filter. A price is current when it was confirmed within the last 6 hours. See [Data freshness](/methodology/data-freshness/).
- **Outlier filter.** When at least 3 marketplaces are present, a lowest ask below 0.5 times or above 2.0 times the median of the lowest asks is rejected. With fewer than 3 marketplaces, the higher of two asks more than 3.0 times apart is rejected, and so is a price above 2.0 times the previous daily close.
- **Hold rule.** If the reference price moves more than 50 percent from its previous hourly value, the previous value is held until two consecutive hourly calculations confirm the move.

Thresholds can change; every change is listed in the change log.

The marketplaces that supply prices are listed on [Data sources](/methodology/data-sources/). The current value is {{market-capitalisation:cs2}}, observed at {{as-of}}.

{{table:capitalisation-by-category}}

## Edge cases

- **More is counted than the day before.** A new marketplace or many new listings raise the figure without any price moving. When the value is more than 8 percent away from the previous daily close, no change is shown until the next closes confirm the new level.
- **Items listed on two marketplaces.** An item listed on two marketplaces at once is counted twice, because the daily listings total adds the listings of every eligible marketplace. This is a known limit of the figure.
- **Thin reference prices.** A reference price from one or two eligible marketplaces carries the low-confidence badge. A variant with one eligible marketplace is left out of the game figure. A variant with two is included, with its badge.
- **No reference price.** A variant without a reference price has no result from the formula, so it adds nothing to the game figure.
- **Stale and expired prices.** A price that is stale, or expired, is excluded from every metric.
- **Listing spikes.** Listed supply is a median over 7 days. A single day with an unusual number of listings moves the figure only slightly.
- **Price moves.** The value moves whenever a reference price moves, even when no item is traded.

## Worked example

Illustrative example: one variant has a reference price of $10.00. Its daily listings totals over the last 7 days are 80, 90, 95, 100, 105, 110 and 120. The median is 100, so its listed market capitalisation is $10.00 × 100 = $1,000.00. A second variant has a reference price of $2.50 and a listed supply median of 400, which adds $1,000.00. A third variant has a reference price from only one eligible marketplace, so it is left out of the game figure. In this example the game figure is $2,000.00.

## Related metrics

- [Market capitalisation](/methodology/market-capitalisation/): the value of one variant and item, from which the game figure is summed.
- [Reference price](/methodology/reference-price/): the median of lowest asks that sets the price in the formula.
- [Volume and listings](/methodology/volume-and-listings/): the daily listings total that sets listed supply.
