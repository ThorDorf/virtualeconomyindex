---
title: "Liquidity"
working-title: ""
slug: "liquidity"
description: "Liquidity is how easily an item can be bought or sold close to its current price. The site measures it with a liquidity score from 0 to 100."
type: glossary
status: published
game: cs2
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
term: "Liquidity"
short-definition: "Liquidity is how easily an item can be bought or sold close to its current price, measured on this site by a liquidity score from 0 to 100."
related-tools: []
related-items: []
related-terms: ["spread", "lowest-ask", "buy-order"]
---

Liquidity is how easily an item can be bought or sold close to its current price, measured on this site by a liquidity score from 0 to 100.

## Explanation

The liquidity score combines four measures: the average daily volume over seven days, the number of listings, the number of marketplaces that sell the item, and the spread between the lowest ask and the highest bid. Each measure is capped, so one very large number cannot dominate the score. Volume carries the largest weight when it is available. Without volume data, its weight moves to listings. When no buyer order exists, the spread measure counts as zero.

The result is a whole number from 0 to 100 with four labels. 0 to 24 is "Very low", 25 to 49 is "Low", 50 to 74 is "Medium" and 75 to 100 is "High". A high score means that a trade is likely to happen quickly at a price close to the one shown. A low score means that a single sale can move the price a long way.

The full formula and its inputs are on the [liquidity score methodology page](/methodology/liquidity-score/).

## Example

The table below lists five variants with the tightest spreads on the site, with their liquidity scores. It is a live table, so its values change with the market.

{{table:spread-and-liquidity:5}}

## Related terms

- [Spread](/glossary/spread/)
- [Lowest ask](/glossary/lowest-ask/)
- [Buy order](/glossary/buy-order/)

See it on the site: [AK-47 | Redline](/cs2/items/ak-47-redline/) and [liquidity score methodology](/methodology/liquidity-score/).
