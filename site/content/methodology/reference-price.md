---
title: "Reference price: methodology"  # H1 of the page; 28 characters, kept as the task fixes it (content/README.md asks for 30 to 60)
slug: "reference-price"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "The reference price is the one price shown for an item: the median of the lowest asks, the price of the game's own exchange, or what players paid."
type: methodology  # content type of this template
status: published
game: all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-25
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: reference-price  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-25
    change: "What players paid lately is the price in Final Fantasy XIV, and in EVE Online and Albion Online when every offer is far above it"
  - date: 2026-12-24
    change: "A graffiti colour priced far above the other colours needs sales or three sellers"
  - date: 2026-12-23
    change: "The cheapest offer leads, one seller on several marketplaces counts once, and a price without support is not shown"
  - date: 2026-12-22
    change: "Prices of Albion Online count for a day after a player saw them"
  - date: 2026-12-22
    change: "With two marketplaces far apart, the lower ask counts"
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The reference price is the one price we show for an item. It is the median of the lowest asks across the marketplaces that sell it.

{{figure:reference-price}}

## Formula

```
Reference price = median of the lowest asks across eligible marketplaces
```

- Each version of an item, such as a wear or a quality, has its own.
- With an even number of marketplaces, it is the mean of the two middle asks.
- It is recalculated every 5 minutes. The last value before 00:00 Coordinated Universal Time is the daily close.

Some games have a single source, such as an exchange run by the game itself. Its price is then the reference price. [Prices in game gold](/methodology/prices-in-game-gold/) shows how that works.

## Inputs and sources

A marketplace counts when:

1. its price was confirmed within the last [6 hours](/methodology/data-freshness/), or for Albion Online seen by a player within about a day;
2. it has at least one of the item for sale;
3. its lowest ask passes the filter below.

## Edge cases

- **Asks far apart.** Nothing costs more than its cheapest offer. An ask above twice the cheapest one is left out.
- **A game's own exchanges.** Their markets are closed to each other, so there an ask below half or above twice the median is left out. Of two asks more than three times apart, the lower one counts.
- **What players paid.** In Final Fantasy XIV the price is the middle of the latest sales. In EVE Online and Albion Online it is too when the offers are more than one and a half times those sales. The page then says so.
- **One seller on several marketplaces.** Bots offer the same item on Market.CSGO, Waxpeer and White.market. Together they count as one seller.
- **Sales say otherwise.** A price above three times what the item recently sold for needs three sellers. Otherwise we show no price.
- **A single copy.** In Counter-Strike 2 and Rust, one copy from the only seller is no price, unless sales support it. The page then names the offer.
- **One colour far above the others.** The colours of one Counter-Strike 2 graffiti cost about the same. A price above twice the middle colour needs sales or three sellers. Otherwise the page names the offer only.
- **Fewer than three marketplaces.** An ask above twice the last daily close is left out, unless two marketplaces agree on it. On a game's own exchange every trade counts.
- **One or two marketplaces.** Where a game has several marketplaces, the price then carries a low-confidence badge.
- **None.** There is no reference price.

## Worked example

Illustrative example: five marketplaces ask $30.10, $31.00, $31.20, $31.90 and $70.00. $70.00 is more than twice the cheapest ask, so it is left out. The two middle asks of the other four are $31.00 and $31.20. The reference price is $31.10.

## Related metrics

- [Lowest ask](/methodology/lowest-ask/)
- [Spread](/methodology/spread/)
- [Liquidity score](/methodology/liquidity-score/)
