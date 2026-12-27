---
title: "How volume and listings are counted"
slug: "volume-and-listings"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "Volume is how many of an item were sold in the last 24 hours, and listings is how many are for sale. We count both and never estimate either one."
type: methodology  # content type of this template
status: published
game: all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-23
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: volume-and-listings  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

Volume is how many of an item were sold in the last 24 hours. Listings is how many are for sale now.

## Formula

```
Volume = units sold in 24 hours, summed over marketplaces that report sales

Listings = units for sale, summed over eligible marketplaces
```

## Inputs and sources

Both come straight from the marketplaces. Beside the volume we say how many of them report sales, so you can see how much of the market it covers.

## Edge cases

- **Nobody reports sales.** Volume is `—`. We never estimate it from listings.
- **Listed twice.** One item offered on two marketplaces counts twice. Listings is therefore the most there can be.
- **Old data.** A marketplace without a current price adds nothing.

## Worked example

Illustrative example: marketplace A sold 12 and lists 40, B sold 4 and lists 25, and C lists 10 but does not report sales. Volume is 16, from 2 of 3 marketplaces. Listings is 75.

## Related metrics

- [Liquidity score](/methodology/liquidity-score/)
- [Market capitalisation](/methodology/market-capitalisation/)
- [Reference price](/methodology/reference-price/)
