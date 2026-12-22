---
title: "CS2 Marketplace Profit Calculator With Fees"
working-title: ""
slug: "profit-calculator"
description: "Work out the cost, proceeds and profit of buying a Counter-Strike 2 item on one marketplace and selling it on another, fees included. No sign-in needed."
type: tool
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-19
updated: 2026-12-19
machine-assisted: true
related-tools:
  - steam-fee-calculator
  - case-expected-value
related-items: []
related-terms:
  - lowest-ask
  - steam-wallet
  - cash-out
disclosure: none
---

This calculator shows the profit or loss of buying a Counter-Strike 2 item on one marketplace and selling it on another, after fees. A fee we have not confirmed is named and left out. Choose the buying and selling marketplaces, enter or look up the two prices, and it shows the cost, the proceeds, each fee, the profit and the break-even sell price. No sign-in is needed.

## How it works

The calculator uses four amounts. Each fee amount is rounded half up to the cent.

- Cost = buy price × (1 + buyer fee + deposit fee).
- Proceeds = sell price × (1 − seller fee), then × (1 − withdrawal fee) when withdrawal is included.
- Profit = proceeds − cost, and return on investment = profit ÷ cost.
- Break-even sell price = the lowest sell price, in whole cents, at which proceeds are at least the cost.

Each marketplace's fees come from its own fee page. The date that page was checked is shown with the result. If a marketplace's fees have not been checked, the calculator says that the fee is not confirmed and does not guess.

On Steam, the buy price is what the buyer pays, and the proceeds follow the rules of the [Steam Market fee calculator](/cs2/tools/steam-fee-calculator/). Steam proceeds are wallet balance: they can be spent on Steam but cannot be cashed out.

Turn on withdrawal to include the fee for moving money out of a marketplace. Turn it off to see the result of trading without withdrawing.

## Worked example

Illustrative example: an item is bought for $50.00 with no buyer fee and sold for $56.00 with a seller fee of 2 percent. The 2 percent is an illustrative rate, not the fee of any marketplace.

- Proceeds: $56.00 × 0.98 = $54.88.
- Profit: $54.88 − $50.00 = $4.88.
- Return on investment: $4.88 ÷ $50.00 = 9.8 percent.
- Break-even sell price: $51.03. At $51.02 the proceeds are $49.9996, which is below the cost, and at $51.03 they are $50.0094.

## Questions and answers

### Why is my profit lower than the price difference?

Fees are taken from both sides of the trade. The buyer fee and deposit fee raise what you pay, and the seller fee and any withdrawal fee lower what you receive. The calculator adds each one as a separate line, so you can see where the difference goes.

### Why can I not cash out my Steam proceeds?

Proceeds from a Steam Market sale are added to the Steam Wallet. Wallet balance can be spent on Steam but cannot be withdrawn as money.

### What is the break-even sell price?

It is the lowest price at which selling covers the cost, after every fee. Selling below it means a loss on that trade.

### What happens when a fee is not confirmed?

The calculator does not guess a fee. It labels that fee as not confirmed, so the result should be read with that in mind.
