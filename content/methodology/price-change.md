---
title: "Price change (24 hours, 7 days, 30 days): methodology"  # H1 of the page, 30 to 60 characters
working-title: ""  # optional: full title of specification section 9.3 when title is shortened
slug: "price-change"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How the price change of a Counter-Strike 2 item is calculated: the reference price now against its values 24 hours, 7 days and 30 days ago."  # 120 to 155 characters
type: methodology  # content type of this template
status: draft  # draft until the review pass (CNT-066) sets published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-18  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: price-change  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The price change of a Counter-Strike 2 item is the percentage change of its reference price over 24 hours, 7 days or 30 days.

## Formula

The 24 hour change is calculated as follows:

24 hour change = reference price now ÷ hourly reference price 24 hours ago − 1

The 7 day and 30 day changes are calculated as follows:

7 day and 30 day change = reference price now ÷ daily close 7 (or 30) days ago − 1

The reference price now is the latest reference price, which is recalculated every 5 minutes. The daily close is the last reference price before 00:00 Coordinated Universal Time on the day in question. Every change is shown as a percentage, rounded to one decimal place.

## Inputs and sources

- **Reference price now:** the median of the lowest asks across eligible marketplaces. See [Reference price](/methodology/reference-price/).
- **Hourly reference price:** the stored hourly value of the reference price, used for the 24 hour change.
- **Daily close:** the stored daily value used for the 7 day and 30 day changes.
- **Marketplaces:** every price comes from a marketplace listed on the [data sources](/methodology/data-sources/) page. Each figure carries its marketplace and the time it was observed.


## Edge cases

- **Missing earlier value:** when the earlier value is missing, the change is shown as "—" with the title "No data". The site does not interpolate, so it never estimates a missing value.
- **Outlier hold:** if the reference price moves more than 50 percent from the previous hourly value, the previous value is held until two consecutive hourly calculations confirm the move. A variant under hold is excluded from movers.
- **Sign and arrow:** a change is shown with one decimal place, a sign and an arrow, for example ▲ +4.1% or ▼ −2.3%. A change of zero is shown as 0.0%. Values above 999.9 are shown as >+999%. Direction is never shown by colour alone.

## Worked example

Illustrative example: an item has a reference price of $31.20 now, and its daily close seven days ago was $30.00. The 7 day change is 31.20 ÷ 30.00 − 1 = 0.04, which is shown as ▲ +4.0%. The numbers are round and chosen for illustration; they are not the price of any real item.

## Change log

Thresholds can change; every change is listed in the change log.

- 18 Dec 2026: First publication.

## Related metrics

- [Reference price](/methodology/reference-price/): the value that every price change is measured from.
- [All-time high and low](/methodology/all-time-high-and-low/): the highest and lowest daily close since our first observation.
- [Liquidity score](/methodology/liquidity-score/): a whole number from 0 to 100 built from volume, listings, marketplace count and spread.
