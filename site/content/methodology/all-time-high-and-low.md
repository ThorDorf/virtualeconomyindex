---
title: "How all-time highs and lows are found"
slug: "all-time-high-and-low"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "The all-time high and low are the highest and lowest daily close of an item since our own records began, each one shown with the day it happened."
type: methodology  # content type of this template
status: published
game: all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-23
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: all-time-high-and-low  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The all-time high and low are the highest and the lowest daily close of an item since our own records began, each with its date.

## Formula

```
All-time high = highest daily close since our first observation

All-time low = lowest daily close since our first observation
```

## Inputs and sources

Only our own daily closes. A daily close is the last [reference price](/methodology/reference-price/) before 00:00 Coordinated Universal Time.

## Edge cases

- **Before our records.** A chart can go back further, with prices from other sources. No high or low is taken from those days.
- **During the day.** A price that came and went between two closes does not count.
- **Low confidence.** A close with the low-confidence badge sets no record.

## Worked example

Illustrative example: an item closed at $10.00 on 2 March, $12.50 on 9 March and $9.00 on 15 March. Its high is $12.50 on 9 March, and its low is $9.00 on 15 March.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Price change](/methodology/price-change/)
- [Data freshness](/methodology/data-freshness/)
