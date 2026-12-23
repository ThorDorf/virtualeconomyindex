---
title: "Movers: methodology"  # H1 of the page, 30 to 60 characters
working-title: ""  # optional: full title of specification section 9.3 when title is shortened
slug: "movers"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How the lists of the largest price rises and falls are filtered for liquidity, recalculated hourly, and which rules Old School RuneScape has of its own."  # 120 to 155 characters
type: methodology  # content type of this template
status: published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-22  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: movers  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
  - date: 2026-12-22
    change: "Old School RuneScape has rules of its own, and all games share the page What moved today"
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - reference-price
  - liquidity
  - daily-close
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The movers lists show the items whose reference price rose or fell most over a chosen window, after filters that leave out prices nobody can reliably trade on.

## Formula

Each eligible variant has a change over the chosen window. The window is 24 hours by default, or 7 days or 30 days:

- 24 hour change = reference price now ÷ hourly reference price 24 hours ago − 1
- 7 day and 30 day change = reference price now ÷ daily close 7 (or 30) days ago − 1

The gainers list shows the largest rises first, and the losers list shows the largest falls first. Each list shows the top 50 variants. The lists are recalculated hourly. Once a day, at the daily close at 00:00 Coordinated Universal Time, a fixed snapshot named "Market today" is taken. The snapshot does not change during the day, while the live lists do.

[What moved today](/movers/) shows the first rows of the 24 hour lists of every game on one page. It uses the same lists, so the same rules apply.

## Inputs and sources

- **Reference price:** the change is measured on the reference price, which is the median of the lowest asks across eligible marketplaces. See [Reference price](/methodology/reference-price/) and [Price change](/methodology/price-change/).
- **Eligibility:** a Counter-Strike 2 variant appears on a movers list only when all four of the following hold:
  - its reference price is at least 1.00 dollar;
  - it has at least 3 marketplaces with a current price;
  - its [liquidity score](/methodology/liquidity-score/) is at least 40;
  - it is not marked low confidence.
- **Old School RuneScape:** its prices come from one place, the Grand Exchange, and one careless trade can set a price for a while. An item is listed there only when all of the following hold:
  - its reference price is at least 1,000 gp;
  - at least 20,000,000 gp of it was traded in the last 24 hours;
  - its liquidity score is at least 40;
  - the prices in force during the last 3 hours do not overlap with its prices around the start of the window. For 24 hours those are the prices in force from 18 to 30 hours ago, and for 7 and 30 days the daily closes of that day and the days beside it.
- **Visitor filters:** a visitor may set a minimum price and a category. These filters narrow the list. They never change the ranking rule or the eligibility rule.
- **Windows:** a window other than 24 hours is chosen with its own window link. The window link does not change which variants are eligible.

## Edge cases

- **Outlier hold:** when the reference price of a variant moves more than 50 percent in one hour, the previous value is held until two consecutive hourly calculations confirm the move. A variant under hold is excluded from the movers lists, even when its move looks large.
- **Low confidence:** a Counter-Strike 2 variant with only one or two marketplaces carries the low-confidence badge and is excluded.
- **Stale and expired prices:** only current marketplace prices count toward the marketplace count and the reference price. Stale and expired prices are described on the [data freshness](/methodology/data-freshness/) page.
- **Missing earlier value:** when the earlier value needed for a window is missing, the change is shown as "—" and the variant is not ranked, because no change can be calculated. The site does not interpolate a value.
- **Gate:** the specification sets a gate of at least 20 eligible rows for the movers pages. What the page shows below that gate is not yet specified.

## Worked example

Illustrative example: a variant has a reference price of 31.20 dollars now and a daily close of 30.00 dollars seven days ago. Its 7 day change is 31.20 ÷ 30.00 − 1 = 0.04, shown as ▲ +4.0 percent. If it passes every eligibility rule, it can appear on the gainers list for the 7 day window. The amounts are round and chosen for illustration. They are not the price of any real item.

## Change log

Thresholds can change; every change is listed in the change log.

- 22 Dec 2026: Old School RuneScape has rules of its own, and all games share the page What moved today.
- 18 Dec 2026: First publication.

## Related metrics

- [Price change](/methodology/price-change/): the percentage change that the movers lists rank.
- [Liquidity score](/methodology/liquidity-score/): the score that a variant must reach to be listed.
- [All-time high and low](/methodology/all-time-high-and-low/): the record values that a large move can reach.
