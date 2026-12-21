---
title: "Methodology"  # H1 of the page; the task fixes this short title
slug: "index"  # lowercase, hyphenated, equals the file name, never changes after publication; the slug index is the hub at /methodology/
description: "The rules behind every number on virtualeconomyindex.com: where prices come from, how each metric is calculated and how corrections are published."  # 120 to 155 characters
type: methodology  # content type of this template
status: published
game: all  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: founder  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: 2026-12-20  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-18  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: hub  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First version."  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

This page states the rules behind every number on the site.

## Principles

Every number on this site carries the marketplace it came from and the time it was observed.

The reference price of a Counter-Strike 2 item is the median of the lowest asks across marketplaces with a current price. No single marketplace sets it. With no eligible marketplace there is no reference price.

A price is current when it was confirmed within the last 6 hours. A price confirmed 6 to 72 hours ago is stale: it is greyed out and excluded from every metric. A price confirmed more than 72 hours ago is not shown.

The daily close is the value at 00:00 Coordinated Universal Time. A daily close is never changed silently; any correction is dated and listed.

When an item has no current price, its page shows the last daily close, labelled with its date.

Every formula is published on the methodology pages, so anyone can recalculate a figure from the stated inputs.

## Metrics

- [Reference price](/methodology/reference-price/): the median of the lowest asks across eligible marketplaces.
- [Lowest ask](/methodology/lowest-ask/): the lowest current listing price across eligible marketplaces.
- [Highest bid](/methodology/highest-bid/): the highest current buy order across marketplaces that publish buy orders.
- [Spread](/methodology/spread/): the lowest ask minus the highest bid, in dollars and as a percentage.
- [Price change](/methodology/price-change/): the percentage change of the reference price over 24 hours, 7 days and 30 days.
- [Volume and listings](/methodology/volume-and-listings/): units sold in 24 hours and the listed quantity across eligible marketplaces.
- [Liquidity score](/methodology/liquidity-score/): a whole number from 0 to 100 built from volume, listings, marketplace count and spread.
- [Market capitalisation](/methodology/market-capitalisation/): the reference price multiplied by listed supply.
- [All-time high and low](/methodology/all-time-high-and-low/): the highest and lowest daily close since our first observation.
- [Case expected value](/methodology/case-expected-value/): the expected value of one case opening and its return on investment.
- [Index rules](/methodology/index-rules/): the rules shared by every index.
- [VEI CS2 100](/methodology/cs2-100/): the 100 largest weapon skins, knives and gloves by listed market capitalisation.
- [VEI CS2 Case Index](/methodology/cs2-case-index/): every weapon case with enough price history, weighted equally.
- [CS2 listed market capitalisation](/methodology/cs2-market-capitalisation/): the market capitalisation of the game in dollars, based on listed supply and not rebased.
- [Marketplace fees](/methodology/marketplace-fees/): every configured fee of each marketplace and the date it was last checked.
- [Movers](/methodology/movers/): the items that rose or fell most over a chosen window.
- [Data freshness](/methodology/data-freshness/): how current, stale and expired prices are defined and shown.
- [Data sources](/methodology/data-sources/): the marketplaces that supply our prices.

## Corrections

Corrections are dated and listed on the page of the metric concerned. A corrected value is never replaced silently.
