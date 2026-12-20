---
title: "Spread"
working-title: ""
slug: "spread"
description: "The spread is the gap between a Counter-Strike 2 variant's lowest ask and its highest bid, in dollars and as a percent. Learn how the site calculates it."
type: glossary
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
term: "Spread"
short-definition: "The spread is the gap between a Counter-Strike 2 variant's lowest ask and its highest bid, in dollars and as a percent of the lowest ask."
related-tools: []
related-items: []
related-terms:
  - lowest-ask
  - buy-order
  - liquidity
  - reference-price
---

The spread is the gap between a Counter-Strike 2 variant's lowest ask and its highest bid, in dollars and as a percent of the lowest ask.

## Explanation

The spread is calculated in two steps. First the site subtracts the highest bid from the lowest ask to get the gap in dollars. Then it divides that gap by the lowest ask and multiplies by 100 to get the spread percent. A small percent means the buyer and seller prices are close.

When the highest bid is above the lowest ask, the spread is negative. The site shows this as it is, with the label "crossed market", because a crossed market means a buyer and a seller could trade at once on that marketplace, which often clears quickly.

When no highest bid exists, the spread cannot be calculated, and the site shows a dash. The liquidity score then counts the spread as zero for that variant, which lowers its score.

A wide spread is a sign that a variant trades slowly or that its buyers and sellers disagree on price. It is one input to the liquidity score, so the two values should be read together.

The spread does not show a trend. It is a snapshot of the current order book at the time of observation.

## Example

A variant with a lowest ask and a highest bid shows both values on its item page, and the spread follows from them. The spread percent is shown beside the dollar gap, so a reader can compare variants with different prices.

## Related terms

- [Lowest ask](/glossary/lowest-ask/)
- [Buy order](/glossary/buy-order/)
- [Liquidity](/glossary/liquidity/)
- [Reference price](/glossary/reference-price/)

See it on the site: [Spread methodology](/methodology/spread/) and [Liquidity score methodology](/methodology/liquidity-score/).
