---
title: "Lowest ask"
working-title: ""
slug: "lowest-ask"
description: "The lowest ask is the cheapest current listing price for a Counter-Strike 2 variant across tracked marketplaces, before buyer fees. See how it is found."
type: glossary
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
term: "Lowest ask"
short-definition: "The lowest ask is the cheapest current listing price for a Counter-Strike 2 variant across the tracked marketplaces, before any buyer fee."
related-tools: []
related-items: []
related-terms:
  - buy-order
  - spread
  - reference-price
  - liquidity
---

The lowest ask is the cheapest current listing price for a Counter-Strike 2 variant across the tracked marketplaces, before any buyer fee.

## Explanation

An ask is the price a seller is currently asking for an item. The lowest ask is the smallest of those prices across every marketplace the site counts as eligible for that variant. It is calculated without buyer fees, so it shows the seller's price, not the total a buyer pays.

Each lowest ask carries the name of the marketplace that holds it, because a buyer needs to know where the cheapest listing is. The total buyer price on each marketplace is shown separately, with its buyer fee, and the marketplace comparison table orders offers by that total.

The lowest ask is not the reference price. The reference price is the median of the lowest asks across marketplaces, so one cheap listing moves the lowest ask but moves the reference price much less. Both values are shown so the reader can see the spread between them.

A marketplace whose listing is far from the others is removed by the outlier filter before the reference price is calculated. The lowest ask is taken from the eligible marketplaces only, so a single error on one marketplace does not set it.

## Example

For the default variant of AK-47 | Redline, the lowest ask on the site is {{lowest-ask:ak-47-redline}}, with the marketplace that lists it. Check the marketplace's buyer fee before you buy there.

## Related terms

- [Buy order](/glossary/buy-order/)
- [Spread](/glossary/spread/)
- [Reference price](/glossary/reference-price/)
- [Liquidity](/glossary/liquidity/)

See it on the site: [Lowest ask methodology](/methodology/lowest-ask/) and [AK-47 | Redline](/cs2/items/ak-47-redline/).
