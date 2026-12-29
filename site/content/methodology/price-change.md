---
title: "How price changes are calculated"
working-title: ""  # optional: full title of specification section 9.3 when title is shortened
slug: "price-change"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "The price change says how many percent the reference price of an item rose or fell over 24 hours, 7 days or 30 days, and what happens without data."
type: methodology  # content type of this template
status: published
game: all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-23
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

The price change says how many percent an item rose or fell over 24 hours, 7 days or 30 days.

## Formula

```
24 hours = reference price now ÷ hourly price 24 hours ago − 1

7 or 30 days = reference price now ÷ daily close 7 or 30 days ago − 1
```

## Inputs and sources

Only the [reference price](/methodology/reference-price/) and its stored history, in the currency the item is priced in.

## Edge cases

- **No earlier price.** We show `—`. We never fill the gap with a guess.
- **Display.** A change has a sign and an arrow, never only a colour. Above 999.9 percent we write >+999%.

## Worked example

Illustrative example: an item costs $31.20 and closed at $30.00 seven days ago. 31.20 ÷ 30.00 − 1 = 0.04, shown as ▲ +4.0%.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Movers](/methodology/movers/)
- [All-time high and low](/methodology/all-time-high-and-low/)
