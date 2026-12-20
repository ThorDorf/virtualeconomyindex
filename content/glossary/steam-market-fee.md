---
title: "Steam Market fee"
working-title: ""
slug: "steam-market-fee"
description: "The Steam Market fee is added on top of a seller's price on the Steam Community Market, so the buyer pays more. See the exact formula."
type: glossary
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
term: "Steam Market fee"
short-definition: "The Steam Market fee is the Steam fee and the Counter-Strike 2 game fee added on each Steam Community Market sale, so the buyer pays more than the seller receives."
related-tools:
  - steam-fee-calculator
related-items: []
related-terms:
  - steam-community-market
  - steam-wallet
  - lowest-ask
  - spread
---

The Steam Market fee is the Steam fee and the Counter-Strike 2 game fee added on each Steam Community Market sale, so the buyer pays more than the seller receives.

## Explanation

On the Steam Community Market two fees are added to the price a seller asks. The Steam fee is 5 percent of the seller's amount and the Counter-Strike 2 game fee is 10 percent. Each fee has a minimum of one cent. The buyer pays the seller's amount plus both fees.

The exact formula works in whole cents. For a seller amount r in cents, the fee is the larger of 1 and the rounded-down 5 percent of r, plus the larger of 1 and the rounded-down 10 percent of r. The buyer pays r plus that fee. Because the fee is rounded, not every buyer price maps to a seller amount, so the calculator shows the nearest reachable buyer price as well.

Because the fee is not a flat percentage, the effective fee changes with the price. A cheap item pays the one-cent minimums, which raises its effective rate.

The fee calculator on the site applies this formula to any amount, in either direction: from the seller's amount to the buyer price, or from a buyer price to the seller's amount.

## Example

If a seller receives $25.00, the two fees are $1.25 and $2.50, so the buyer pays $28.75. The same formula applied to a buyer price of $1.00 gives a seller amount of $0.88.

## Related terms

- [Steam Community Market](/glossary/steam-community-market/)
- [Steam Wallet](/glossary/steam-wallet/)
- [Lowest ask](/glossary/lowest-ask/)
- [Spread](/glossary/spread/)

See it on the site: [Steam Market fee calculator](/cs2/tools/steam-fee-calculator/).
