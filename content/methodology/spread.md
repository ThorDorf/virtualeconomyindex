---
title: "Spread: methodology"  # H1 of the page; the task fixes the metric name, shorter than 30 characters
slug: "spread"
description: "How virtualeconomyindex.com calculates the spread for a Counter-Strike 2 item: the lowest ask minus the highest bid, in dollars and as a percent."  # 120 to 155 characters
type: methodology
status: published  # only CNT-066 sets published
game: cs2
author: editorial-team
reviewer: founder
reviewed: 2026-12-20
published: 2026-12-20
updated: 2026-12-20
machine-assisted: true
metric: spread
changelog:
  - date: 2026-12-20
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

The spread is the gap between the lowest price at which a Counter-Strike 2 variant is offered for sale and the highest price a buyer currently offers, in dollars and as a percent of the lowest ask.

## Formula

`spread = lowest ask − highest bid`

`spread percent = spread ÷ lowest ask × 100`

The spread is in United States dollars. The spread percent is the spread divided by the lowest ask, multiplied by 100. A negative spread is shown as it is, with the label "crossed market".

## Inputs and sources

The inputs are the [lowest ask](/methodology/lowest-ask/) and the [highest bid](/methodology/highest-bid/) of the same variant, calculated from current prices only. A price is current when it was confirmed within 6 hours. Thresholds can change; every change is listed in the change log. Because the two inputs may come from different marketplaces, the spread describes the market as a whole and not one marketplace.

## Edge cases

- **No bid.** When there is no highest bid, there is no spread, and the value is `—`.
- **No ask.** When there is no eligible lowest ask, there is no spread, and the value is `—`.
- **Crossed market.** When the highest bid is above the lowest ask, the spread is negative. We show the negative number unchanged and add the label "crossed market". We do not set it to zero.
- **Stale data.** A stale price is excluded, so a spread is never calculated from it.

## Worked example

Illustrative example: the lowest ask is 31.20 dollars and the highest bid is 29.80 dollars. The spread is 31.20 − 29.80 = 1.40 dollars. The spread percent is 1.40 ÷ 31.20 × 100 = 4.5. If the highest bid were 32.00 dollars instead, the spread would be −0.80 dollars and the page would show it with the label "crossed market".

## Change log

The first publication of this page is listed in the change log of the front matter. Every later change to the formula or to a threshold is added there with its date.

## Related metrics

- [Lowest ask](/methodology/lowest-ask/), the first input of the spread.
- [Highest bid](/methodology/highest-bid/), the second input of the spread.
- [Liquidity score](/methodology/liquidity-score/), which uses the spread percent as one input.
