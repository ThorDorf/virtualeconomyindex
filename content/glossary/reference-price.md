---
title: "Reference price"
working-title: ""
slug: "reference-price"
description: "The reference price of an item is the median of the lowest asks across the marketplaces that sell it. It is rounded to cents and shown on every item page."
type: glossary
status: published
game: cs2
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
term: "Reference price"
short-definition: "The reference price of an item is the median of the lowest asks across the marketplaces that currently sell it, rounded to cents."
related-tools: []
related-items:
  - "ak-47-redline"
related-terms: ["lowest-ask", "daily-close", "market-capitalisation"]
---

The reference price of an item is the median of the lowest asks across the marketplaces that currently sell it, rounded to cents.

## Explanation

A marketplace counts in the median only when its price feed is switched on, its price is current and it has at least one listing. With an even number of marketplaces, the reference price is the mean of the two middle values. Steam counts as one marketplace. With one or two eligible marketplaces the figure carries a low-confidence badge, and with none there is no reference price at all.

A median reduces the effect of one unusually cheap or expensive listing. The site also filters outliers. When at least three marketplaces are present, a lowest ask below half or above twice the median is rejected. With fewer marketplaces, a price is compared with the previous daily close instead. A reference price that moves more than 50 percent from the previous hourly value is held until two consecutive calculations confirm the move.

The reference price is recalculated at each price update. An hourly value is stored for history, and the daily close is the last value before 00:00 Coordinated Universal Time. The reference price is not a price you can buy at on every marketplace. It is a single figure for comparison.

The rules are on the [reference price methodology page](/methodology/reference-price/).

## Example

The reference price of [AK-47 | Redline](/cs2/items/ak-47-redline/) is {{price:ak-47-redline}}, as of {{as-of}}. Because it is a median, the figure can sit between two marketplaces' prices rather than equal either one.

## Related terms

- [Lowest ask](/glossary/lowest-ask/)
- [Daily close](/glossary/daily-close/)
- [Market capitalisation](/glossary/market-capitalisation/)

See it on the site: [AK-47 | Redline](/cs2/items/ak-47-redline/) and [reference price methodology](/methodology/reference-price/).
