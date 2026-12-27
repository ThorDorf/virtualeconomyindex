---
title: "The rules every index follows"
slug: "index-rules"
description: "The rules every Virtual Economy Index index follows: chain-linked values, hourly updates, the daily close, monthly rebalancing and the quality gate."  # 120 to 155 characters
type: methodology
status: published
game: all
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-23
machine-assisted: true
metric: index-rules
changelog:
  - date: 2026-12-23
    change: "A price more than 25 percent away from the closes before it waits for a second day. Indexes of a fixed set of items added"
  - date: 2026-12-22
    change: "An index starts on the first day with its full constituent set instead of after 14 days of our own prices"
  - date: 2026-12-18
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

An index shows a whole market in one number. Each of ours starts at 1,000.00, moves with the prices of its items and is recalculated every hour.

## Formula

```
Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )
```

- `r` is the last time the weights were set.
- `w_i` is the weight of item i, fixed at that time.
- `P_i` is the [reference price](/methodology/reference-price/) of item i.

The base date, when the index is exactly 1,000.00, is on the page of each index. A line that goes back further shows what the first items were worth on each earlier day, calculated from imported price history.

An index of a fixed set, such as a set of gear, has no weights to choose. It moves exactly as the cost of the set does.

## Inputs and sources

Only current reference prices. Which items an index holds, and how they are weighted, is on its own page. An index of a game with its own currency is calculated in that currency.

The daily close at 00:00 Coordinated Universal Time is final when:

- at least 90 percent of the items have a price;
- at least 3 marketplaces are live, or at least one market of a game that trades inside the game;
- the index moved less than 8 percent that day.

Otherwise the close is provisional until we have checked it.

## Edge cases

- **Once a month.** The items and weights are set again on the first day of the month.
- **A strange price.** One careless trade can set a price that is far off. A price more than 25 percent away from the two closes before it counts only when a second day confirms it. Until then the middle one of the three counts.
- **An item without a price.** It keeps its last price for up to 7 days. Then it leaves, and the others share its weight.
- **Corrections.** A close is never changed silently. A correction is listed on this page with its date.

## Worked example

Illustrative example: three items weigh 50, 30 and 20 percent. Since the weights were set, they moved by +10, −5 and +10 percent. The index goes from 1,000.00 to 1,055.00.

## Related metrics

- [All indexes](/indexes/)
- [Reference price](/methodology/reference-price/)
- [Market capitalisation](/methodology/market-capitalisation/)
