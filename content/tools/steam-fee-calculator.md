---
title: "Steam Market Fee Calculator (Exact to the Cent)"
working-title: ""
slug: "steam-fee-calculator"
description: "Work out the exact Steam Market fee on a Counter-Strike 2 item, from a seller amount or a buyer price, to the cent. It is free, and no sign-in is needed."
type: tool
status: published
game: cs2
author: editorial-team
reviewer: founder
reviewed: 2026-12-20
published: 2026-12-20
updated: 2026-12-20
machine-assisted: true
related-tools:
  - float-ranges
related-items: []
related-terms:
  - steam-market-fee
  - steam-wallet
  - cash-out
disclosure: none
---

This calculator shows the exact Steam Market fee on a Counter-Strike 2 item, in either direction. Enter the amount a seller wants to receive, or the price a buyer pays, and it returns both amounts to the cent. No sign-in is needed.

## How it works

Steam takes 5 percent of the seller's amount, and the Counter-Strike 2 publisher fee takes a further 10 percent. Each part has a minimum of one cent. For a seller amount in cents, the Steam part is the larger of 1 cent and 5 percent of the amount, rounded down. The publisher part is the larger of 1 cent and 10 percent of the amount, rounded down. The buyer pays the seller amount plus both parts.

Written as a formula: fee(r) = max(1, floor(0.05 × r)) + max(1, floor(0.10 × r)), and the buyer pays r + fee(r), with r in cents.

Going the other way, the calculator finds the largest seller amount r for which r + fee(r) is at most the buyer price. A flat percentage is wrong here: the one-cent minimums change small amounts, and not every buyer price can be reached in whole cents. When the entered buyer price cannot be reached, the calculator shows the "actual buyer price": the nearest reachable price below the amount entered.

## Worked example

These examples are fixed illustrations of the formula. They are not market prices.

- If the seller should receive $25.00, the fee is 125 + 250 = 375 cents, so the buyer pays $28.75.
- If the buyer pays $1.00, the seller receives $0.88, because 88 + 4 + 8 = 100 cents.
- If the buyer pays $0.45, a seller amount of 40 cents costs the buyer 46 cents, and 39 cents costs 43 cents. So the seller receives $0.39, and the actual buyer price is $0.43.

## Questions and answers

### Why does the buyer pay more than I receive?

Steam adds two fees on top of the seller's amount: 5 percent for Steam and 10 percent for the Counter-Strike 2 publisher fee. Together they add about 15 percent of what the seller receives.

### Why is my price not reachable?

Each fee is rounded down to a whole cent, so only some buyer prices match a seller amount exactly. The calculator shows the nearest lower reachable price as the actual buyer price.

### Is the fee the same for every game?

This calculator applies only the two rates set for Counter-Strike 2. It does not calculate fees for other games.

### Can I withdraw Steam Wallet money?

Proceeds from Steam Market sales stay in the Steam Wallet and cannot be withdrawn.
