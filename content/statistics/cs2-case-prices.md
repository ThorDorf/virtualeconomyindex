---
title: "CS2 Case Prices"
working-title: ""
slug: "cs2-case-prices"
description: "What Counter-Strike 2 cases cost today: the typical, cheapest and dearest case, how many rose or fell in 30 days, and a full price list to cite."
type: statistics
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-22
updated: 2026-12-22
machine-assisted: true
related-tools: []
related-items: []
related-terms: []
sources:
  - title: "Virtual Economy Index: how the reference price is calculated"
    url: "https://virtualeconomyindex.com/methodology/reference-price/"
  - title: "Virtual Economy Index: data sources and attribution"
    url: "https://virtualeconomyindex.com/methodology/data-sources/"
disclosure: none
---

Every figure below is worked out from the prices we collect across marketplaces, and changes when they do. Each sentence can be quoted on its own.

## Key figures

- As of {{statistic:cs2-case-prices.as-of}}, we follow the prices of {{statistic:cs2-case-prices.cases-tracked}} Counter-Strike 2 cases.
- The median case costs {{statistic:cs2-case-prices.median-case-price}}: half of all cases cost less, half cost more.
- The cheapest case is the {{statistic:cs2-case-prices.cheapest-case-name}} at {{statistic:cs2-case-prices.cheapest-case-price}}.
- The most expensive case is the {{statistic:cs2-case-prices.most-expensive-case-name}} at {{statistic:cs2-case-prices.most-expensive-case-price}}.
- Cases that rose in price over the last 30 days: {{statistic:cs2-case-prices.cases-up-30-days}}. Cases that fell: {{statistic:cs2-case-prices.cases-down-30-days}}.
- The median case changed by {{statistic:cs2-case-prices.median-change-30-days}} in those 30 days.
- Across the {{statistic:cs2-case-prices.cases-valued}} cases whose contents we can value, the median return of an opening is {{statistic:cs2-case-prices.median-return-ratio}} of the price of the case and its key, on average over many openings.
- The VEI CS2 Case Index, which follows cases as a group, stood at {{statistic:cs2-case-prices.case-index-value}} points at the last daily close.

{{chart:index:cs2-case-index:90-days}}

## Every case by price

{{table:case-prices:all}}

What you get back from opening each of them, and why it is almost always less than you pay, is in [is opening CS2 cases worth it](/learn/is-opening-cs2-cases-worth-it-expected-value-of-every-case/).

## Method and limits

The price of a case is its [reference price](/methodology/reference-price/): the median of the lowest asking prices on the marketplaces we follow. It is what sellers ask, not what buyers have paid, and it does not include any fee a marketplace adds.

A case without a current price is left out of every count. We began collecting prices in December 2026. For days before that, the comparison uses an estimate made from published past sale prices, adjusted to the level of our first own price. For a case that costs a few cents, a move of one cent is already a large percentage. The average return uses the published drop odds and today's prices of the contents, as described in the [case expected value method](/methodology/case-expected-value/). A single opening usually returns far less than the average, because rare items carry much of it.

The index has its own rules for which cases count and how much, set out in the [VEI CS2 Case Index method](/methodology/cs2-case-index/).

This is information, not financial advice.
