---
title: "Marketplace fees: methodology"  # H1 of the page, 30 to 60 characters
working-title: ""  # optional: full title of specification section 9.3 when title is shortened
slug: "marketplace-fees"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How each Counter-Strike 2 marketplace fee is read from its own fee page, dated, used in the profit calculator, and shown in comparisons with any buyer fee."  # 120 to 155 characters
type: methodology  # content type of this template
status: published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-18  # YYYY-MM-DD, changes only on a material change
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

A marketplace fee is the percentage or amount that a marketplace charges a buyer or a seller, and it changes what an item really costs or what the seller really receives.

## Formula

The profit calculator uses these formulas, written as the specification states them:

- Cost = buy price × (1 + buyer fee + deposit fee)
- Proceeds = sell price × (1 − seller fee), then × (1 − withdrawal fee) when withdrawal is included
- Profit = proceeds − cost
- Return on investment = profit ÷ cost
- Break-even sell price = the lowest sell price in cents at which proceeds are at least the cost

Each fee amount is rounded half up to the cent. The Steam Community Market is the exception to the flat percentage: its proceeds come from the calculation of the [Steam Market fee calculator](/cs2/tools/steam-fee-calculator/), because Steam adds its fees on top of the seller's amount. Steam proceeds are Steam Wallet balance, which cannot be withdrawn, and the calculator says so.

## Inputs and sources

- **Fee values:** each fee is read from the marketplace's own fee page, never from a third party or a forum.
- **Source address and check date:** the stored fees of a marketplace keep the address of its main fee page and the date they were checked. The check date is shown beside the fee.
- **Fee not confirmed:** a fee not yet read from its page is shown as "fee not confirmed", and the calculator does not estimate it.
- **Configuration:** fees are kept in configuration, not in program code, so a corrected fee is a configuration change with a new check date.

{{table:marketplace-fees}}

## Edge cases

- **Buyer fee not in the price:** a price that excludes a buyer fee the buyer pays on top is marked as such in any comparison row. The ranking still follows the price the buyer pays.
- **Withdrawal:** a withdrawal fee is added only when the "include withdrawal" option is on, which is off by default.
- **Fee that varies:** where a fee depends on the item, the price or the payment method, the table gives the published range or rates in words. The calculator treats such a fee as not confirmed and does not pick one for the visitor.
- **Rounding:** each fee amount is rounded half up to the cent, so a total can differ by one cent from the sum of unrounded values.

## Worked example

Illustrative example: an item is bought for 50.00 dollars with no buyer fee and sold for 56.00 dollars. The seller fee is written as the rate s, because this page states no marketplace's fee. Proceeds are 56.00 × (1 − s), profit is the proceeds minus 50.00, and the break-even sell price is 50.00 ÷ (1 − s), rounded up to the next cent. The amounts are round and chosen for illustration. They are not the price of any real item, and they say nothing about any marketplace's fee.

## Change log

- 18 Dec 2026: First publication.

## Related metrics

- [Lowest ask](/methodology/lowest-ask/): the price a buyer can pay now, before any fee is added.
- [Spread](/methodology/spread/): the gap between the lowest ask and the highest bid, which fees narrow or widen in practice.
- [Reference price](/methodology/reference-price/): the value that comparisons are measured against.
