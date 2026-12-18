---
title: "Liquidity score: methodology"  # H1 of the page; the task fixes this title (28 characters, below the 30 of content/README.md section 2)
slug: "liquidity-score"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How the liquidity score of a Counter-Strike 2 variant is built from volume, listings, marketplaces and spread, with the formula, edge cases and an example."  # 120 to 155 characters
type: methodology  # content type of this template
status: draft  # draft until the review pass (CNT-066) sets published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-18  # YYYY-MM-DD, changes only on a material change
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

The liquidity score is a whole number from 0 to 100 that shows how easily a Counter-Strike 2 variant can be bought and sold, based on its volume, its listings, the number of marketplaces that price it and the width of its spread.

## Formula

The score is calculated as follows:

round(100 × (0.40·V + 0.30·L + 0.20·M + 0.10·S))

Each of the four components is a number from 0 to 1:

- V (volume) = min(1, log10(1 + average daily volume over 7 days) ÷ log10(101))
- L (listings) = min(1, log10(1 + listings) ÷ log10(501))
- M (marketplaces) = min(1, eligible marketplaces ÷ 8)
- S (spread) = 1 − min(1, max(0, spread percent) ÷ 30)

Here log10 is the base-10 logarithm, and min and max keep each value inside its limits. The result is rounded to the nearest whole number.

## Inputs and sources

The score uses four inputs. All of them come from the marketplace connectors listed on the [data sources page](/methodology/data-sources/), and each one is recalculated from the prices that are current at the time of calculation.

- **Average daily volume over 7 days.** The units sold per day, averaged over the last 7 days. Each day counts the units sold on the marketplaces that report sales.
- **Listings.** The listed quantity summed across all eligible marketplaces.
- **Eligible marketplaces.** A marketplace counts when its connector is switched on, its price is current, it has at least one listing and the outlier filter has not rejected its price. A price is current under the rules of the [data freshness page](/methodology/data-freshness/).
- **Spread percent.** The lowest ask minus the highest bid, divided by the lowest ask, multiplied by 100. A spread is taken from the marketplaces that publish buy orders.

Thresholds and weights are written in the formula as the specification states them. Every number on the page that shows a value of the site is filled from the site's own data when the page is built.

## Edge cases

- **Volume unavailable.** When volume is unavailable for a variant, its weight of 0.40 moves to listings, so the listings weight becomes 0.70 and the formula reads round(100 × (0.70·L + 0.20·M + 0.10·S)).
- **No highest bid.** When no buy order exists for a variant, the spread term S is 0, so the spread adds nothing to the score.
- **Crossed market.** A negative spread is treated as 0 in the formula, so S is 1. The spread itself is still shown as a negative number with the label "crossed market".
- **Very wide spread.** A spread of 30 percent or more gives S = 0.
- **Components above their limits.** Volume of 100 units a day or more gives V = 1. Listings of 500 or more give L = 1. Eight or more eligible marketplaces give M = 1.
- **Labels.** A score from 0 to 24 is labelled "Very low", 25 to 49 "Low", 50 to 74 "Medium" and 75 to 100 "High".
- **Use in other pages.** The default variant of an item is its normal variant with the highest liquidity score. The movers table includes only variants with a score of at least 40, and the VEI CS2 100 index includes only variants with a score of at least 50.

## Worked example

Illustrative example: a variant has an average daily volume of 9 units over 7 days, 49 listings, 4 eligible marketplaces and a spread of 6 percent. Its components are:

- V = log10(10) ÷ log10(101) = 0.499
- L = log10(50) ÷ log10(501) = 0.629
- M = 4 ÷ 8 = 0.5
- S = 1 − 6 ÷ 30 = 0.8

The score is round(100 × (0.40 × 0.499 + 0.30 × 0.629 + 0.20 × 0.5 + 0.10 × 0.8)) = round(56.83) = 57. A score of 57 has the label "Medium".

## Change log

Thresholds can change; every change is listed in the change log.

- 2026-12-18: First publication.

## Related metrics

- [Reference price](/methodology/reference-price/): the eligible marketplaces that enter the score are the same ones that set the reference price.
- [Volume and listings](/methodology/volume-and-listings/): the volume and listings inputs of this score.
- [Spread](/methodology/spread/): the spread percent that sets the spread term of this score.
