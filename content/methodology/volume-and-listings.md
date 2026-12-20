---
title: "Volume and listings: methodology"  # H1 of the page, 30 to 60 characters
slug: "volume-and-listings"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How we count units sold in the last 24 hours and the listed quantity across eligible marketplaces, with the inputs, edge cases and a worked example."  # 120 to 155 characters
type: methodology  # content type of this template
status: published  # draft until the review pass (CNT-066) sets published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: founder  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: 2026-12-20  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-20  # YYYY-MM-DD of first publication
updated: 2026-12-20  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: volume-and-listings  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-20  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

Volume is the number of units of a Counter-Strike 2 item sold in the last 24 hours, and listings is the number of units offered for sale across the marketplaces we track.

## Formula

**Volume** is the sum of units sold in the last 24 hours over every marketplace that reports sales:

Volume = sum of units sold in the last 24 hours, over marketplaces that report sales

**Listings** is the sum of the listed quantity across every eligible marketplace:

Listings = sum of listed quantity, over eligible marketplaces

Neither figure is averaged, weighted or estimated. Volume is a count of completed sales; listings is a count of units currently offered.

## Inputs and sources

Volume uses the sales reported by each marketplace connector for the default variant of the item, over the last 24 hours. Listings uses the listed quantity that each eligible marketplace reports for the same variant at the time of observation. A marketplace is eligible when its price for the item is current, as defined on the data freshness page.

Every figure carries the marketplace it came from and the time it was observed, in Coordinated Universal Time. The observation time of the data is shown on every page.

The number of reporting marketplaces is shown beside every volume figure, so a reader can see how much of the market the figure covers.

## Edge cases

When no marketplace reports sales, volume is shown as `—`. It is never estimated from listings, prices or any other figure.

When only some marketplaces report sales, volume is the sum over those marketplaces only. The number of reporting marketplaces beside the figure shows the difference.

An item listed on two marketplaces at the same time is counted twice in listings. This is a known limit of the metric. Because the same unit is offered on both marketplaces, the listings figure is an upper count of available units, not of distinct units.

A marketplace with no eligible price contributes nothing to listings and is not shown as zero.

Thresholds can change; every change is listed in the change log.

## Worked example

Illustrative example: an item has three marketplaces with a current price. Marketplace A reports 12 units sold in the last 24 hours, marketplace B reports 4 units sold and marketplace C reports no sales data. Marketplace A lists 40 units, marketplace B lists 25 units and marketplace C lists 10 units.

Volume is 12 + 4 = 16 units, shown with the note that 2 of the 3 marketplaces report sales. Listings is 40 + 25 + 10 = 75 units, because all three marketplaces have an eligible price.

If marketplace A and marketplace B reported no sales, volume would be `—`, and listings would still be 75 units.

## Change log

- 2026-12-20: First publication. The formulas, edge cases and the rule that volume is never estimated are stated as in the specification.

## Related metrics

- [Reference price](/methodology/reference-price/): the median of the lowest asks across eligible marketplaces, which decides which marketplaces are counted.
- [Liquidity score](/methodology/liquidity-score/): a whole number from 0 to 100 that uses volume, listings, marketplace count and spread.
- [Market capitalisation](/methodology/market-capitalisation/): the reference price multiplied by listed supply.
