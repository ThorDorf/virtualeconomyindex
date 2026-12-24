---
title: "Liquidity score: methodology"  # H1 of the page; the task fixes this title (28 characters, below the 30 of content/README.md section 2)
slug: "liquidity-score"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "The liquidity score says from 0 to 100 how easy an item is to trade, based on its sales, its listings, its marketplaces and the width of its spread."
type: methodology  # content type of this template
status: published
game: all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-23
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: liquidity-score  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The liquidity score says how easy an item is to buy and sell, from 0 to 100.

| Score | Label |
|---|---|
| 75 to 100 | High |
| 50 to 74 | Medium |
| 25 to 49 | Low |
| 0 to 24 | Very low |

## Formula

```
Score = round(100 × (0.40·V + 0.30·L + 0.20·M + 0.10·S))
```

- **V**, sales = min(1, log10(1 + units sold in the last 24 hours) ÷ log10(101))
- **L**, listings = min(1, log10(1 + listings) ÷ log10(501))
- **M**, marketplaces = min(1, eligible marketplaces ÷ 8)
- **S**, spread = 1 − min(1, max(0, spread percent) ÷ 30)

Each part runs from 0 to 1. It is full at 100 sales a day, 500 listings, 8 marketplaces or no spread.

## Inputs and sources

[Volume and listings](/methodology/volume-and-listings/), the number of marketplaces behind the [reference price](/methodology/reference-price/), and the [spread](/methodology/spread/).

## Edge cases

- **No sales figures.** Their weight of 0.40 moves to listings.
- **No bid.** The spread adds nothing.
- **Bid above the ask.** The spread counts as zero, so its part is full.

## Worked example

Illustrative example: 9 sales a day, 49 listings, 4 marketplaces and a spread of 6 percent give V = 0.499, L = 0.629, M = 0.5 and S = 0.8. The score is 57, which is Medium.

## Related metrics

- [Volume and listings](/methodology/volume-and-listings/)
- [Spread](/methodology/spread/)
- [Movers](/methodology/movers/)
