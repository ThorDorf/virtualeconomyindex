---
title: "All-time high and low: methodology"  # H1 of the page, 30 to 60 characters
slug: "all-time-high-and-low"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How we calculate the all-time high and low of a Counter-Strike 2 item: the highest and lowest daily close since our first observation, with their dates."  # 120 to 155 characters
type: methodology  # content type of this template
status: published  # draft until the review pass (CNT-066) sets published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: founder  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: 2026-12-20  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-20  # YYYY-MM-DD of first publication
updated: 2026-12-20  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: all-time-high-and-low  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-20  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The all-time high and low of a Counter-Strike 2 item are the highest and the lowest daily close we have recorded since our first observation of it, each shown with its date.

## Formula

- All-time high: the maximum daily close since our first observation, with the date on which it occurred.
- All-time low: the minimum daily close since our first observation, with the date on which it occurred.
- Both values are labelled "since" followed by the date of our first observation.
- A new extreme is recorded only when the low-confidence badge is absent on that daily close.

## Inputs and sources

The only input is the series of daily closes of the item's default variant. A daily close is the last reference price before 00:00 Coordinated Universal Time. The reference price is the median of the lowest asks across eligible marketplaces, and each figure on the page names the time it was observed.

The low-confidence badge appears when the reference price rests on one or two eligible marketplaces. The date in the label is the date of the site's first price observation, the same for every item.

## Edge cases

Prices before our first observation are not included. The all-time high and low on this page therefore do not describe the whole history of an item on the market. They describe the history that we have recorded, and the label states the date from which we have recorded it.

Intraday values do not count. Only daily closes are compared, so a price that was reached and left during a day does not set a new extreme.

A daily close that carries the low-confidence badge does not set a new extreme, even when it is higher than the recorded high or lower than the recorded low.

## Worked example

Illustrative example: our first price observation was on 1 March. Its daily closes were $10.00 on 2 March, $12.50 on 9 March and $9.00 on 15 March, all with the badge absent. The all-time high is then $12.50 on 9 March and the all-time low is $9.00 on 15 March, both labelled since 1 March. A daily close of $14.00 on 17 March that carries the low-confidence badge would not set a new all-time high, so the high stays at $12.50.

## Change log

Every change to a formula, a threshold or an edge case is listed in the change log, with its date. Thresholds can change; every change is listed in the change log.

## Related metrics

- [Reference price](/methodology/reference-price/): the median of the lowest asks that gives each daily close.
- [Price change](/methodology/price-change/): the percentage change of the reference price over 24 hours, 7 days and 30 days.
- [Data freshness](/methodology/data-freshness/): how current, stale and expired prices are defined and shown.
