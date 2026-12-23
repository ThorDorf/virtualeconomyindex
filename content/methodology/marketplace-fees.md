---
title: "What marketplaces charge"
working-title: ""  # optional: full title of specification section 9.3 when title is shortened
slug: "marketplace-fees"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How we read the fee of each marketplace from its own fee page, when we checked it, and how it changes what a buyer pays and what a seller receives."  # 120 to 155 characters
type: methodology  # content type of this template
status: published
game: all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-23
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: marketplace-fees  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - steam-fee-calculator
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - steam-market-fee
  - lowest-ask
  - spread
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

A fee changes what an item really costs, or what the seller really gets. We read every fee on the marketplace's own page and show the day we checked it.

{{table:marketplace-fees}}

## Formula

- Cost = buy price × (1 + buyer fee + deposit fee)
- Proceeds = sell price × (1 − seller fee), then × (1 − withdrawal fee) if you take the money out
- Profit = proceeds − cost

Each fee is rounded to the cent. The Steam Community Market adds its fees on top of the seller's amount, so it has [a calculator of its own](/cs2/tools/steam-fee-calculator/), and its proceeds stay in the Steam Wallet.

## Inputs and sources

Only the fee page of each marketplace, never a forum or another site. A fee we have not read there is marked "fee not confirmed", and no calculation uses it.

Exchanges inside a game have a tax instead. The page of the game says how much.

## Edge cases

- **Fees that vary.** If a fee depends on the item or the way you pay, the table says so in words, and the calculator leaves it out.
- **Buyer fee on top.** The row in a comparison says so.

## Worked example

Illustrative example: you buy for $50.00 without a buyer fee and sell for $56.00 with a seller fee of 5 percent. You receive $53.20, so the profit is $3.20.

## Related metrics

- [Lowest ask](/methodology/lowest-ask/)
- [Spread](/methodology/spread/)
- [Reference price](/methodology/reference-price/)
