---
title: "How movers are chosen"
working-title: ""  # optional: full title of specification section 9.3 when title is shortened
slug: "movers"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How the lists of the largest price rises and falls are made: which items count, how often the lists are calculated and why some prices are left out."
type: methodology  # content type of this template
status: published
game: all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-25
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: movers  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
  - date: 2026-12-22
    change: "Some games have limits of their own, and all games share the page What moved today"
  - date: 2026-12-23
    change: "Every move needs the cheapest offer to follow in games with several marketplaces"
  - date: 2026-12-25
    change: "In games with one price source, a move of 24 hours must start from the usual price of the three days before"
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - reference-price
  - liquidity
  - daily-close
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The movers are the items that rose or fell most. Prices that nobody can really trade at are left out.

## Formula

The lists rank the [price change](/methodology/price-change/) over 24 hours, 7 days or 30 days. Each shows up to 50 items and is recalculated every hour. [What moved today](/movers/) shows the first rows of every game.

## Inputs and sources

Where several marketplaces sell the items of a game, an item is listed when:

- it costs at least $1.00;
- at least 3 marketplaces have a current price, or 2 in a game with fewer marketplaces;
- its [liquidity score](/methodology/liquidity-score/) is at least 40, or 25 in a game with few offers;
- where 3 marketplaces are needed, its price has no low-confidence badge.

A game with a single price source has limits of its own, because there one careless trade can set a price. An item must then cost more than small change and trade often enough for its price to mean something. Some sources give no trade counts. There a card needs a price that moved over several days, and an item of an exchange needs many offers.

## Edge cases

- **One odd offer.** With several marketplaces, a rise or fall counts when the cheapest offer moved along and the price does not merely return to that of the week or month before.
- **An odd price that ends.** Where one price source counts, a rise or fall of 24 hours must start near the usual price of the three days before. Otherwise a strange price that stood for a day would look like a crash when it ends.
- **No earlier price.** The item is left out.
- **Impossible changes.** Where an exchange gives no trade counts for past days, a rise to more than about five times the price and a fall of the same size are left out. They usually come from one odd trade.
- **Your own filters.** They shorten the list and never change its order.

## Worked example

Illustrative example: an item costs $31.20 and closed at $30.00 seven days ago. It rose 4.0 percent. If it meets the rules above, it is among the week's gainers with that figure.

## Related metrics

- [Price change](/methodology/price-change/)
- [Liquidity score](/methodology/liquidity-score/)
- [Data freshness](/methodology/data-freshness/)
