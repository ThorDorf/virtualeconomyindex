---
title: "Steam Market fees explained: what sellers really receive"
slug: "steam-market-fees-explained-what-sellers-really-receive"
description: "How much does Steam take from a Counter-Strike 2 sale? See how the fee is split, why it is rounded, what a seller receives and where the money stays."
type: article
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
takeaways:
  - "Steam adds its fee on top of the amount the seller receives, so the buyer's price is higher than the seller's proceeds."
  - "The fee is two parts, each rounded down to whole cents with a one cent minimum, so cheap items pay a larger share than expensive ones."
  - "Proceeds from a Steam Community Market sale stay in the Steam Wallet, so compare marketplaces by what you can actually withdraw."
related-tools:
  - steam-fee-calculator
related-items: []
related-terms:
  - steam-market-fee
  - steam-wallet
  - cash-out
sources:
  - title: "Steam Support: Community Market FAQ"
    url: "https://help.steampowered.com/faqs/view/61F0-72B7-9A18-C70B"
  - title: "Steam Subscriber Agreement"
    url: "https://store.steampowered.com/subscriber_agreement/"
  - title: "Virtual Economy Index: marketplace fees methodology"
    url: "https://virtualeconomyindex.com/methodology/marketplace-fees/"
disclosure: none
---

Steam takes a fee on every Counter-Strike 2 sale on its Community Market, and the buyer pays it on top of what the seller receives. The seller fee is currently {{fee:steam-community-market:seller}}. It is split into a Steam part and a game part, each rounded down to whole cents.

## How much does Steam take from a sale?

The [Steam Community Market](/marketplaces/steam-community-market/) does not subtract a fee from the seller's price. It adds the fee to the seller's amount, and the buyer pays the total. When you list an item, Steam asks what you want to receive and shows the buyer price next to it.

The fee has two parts. One goes to Steam. The other goes to the publisher of the game, which for Counter-Strike 2 is Valve. Both are calculated from the amount the seller receives, not from the buyer's price. The [Steam Market fee](/glossary/steam-market-fee/) is therefore a percentage of the seller's amount, not a percentage of the total.

Our table lists every marketplace we track, with its fees.

{{table:marketplace-fees}}

The table above shows the fees of every marketplace as of {{as-of}}.

{{fee-checked:steam-community-market}}

That is the date the Steam fee was last checked, as of {{as-of}}. The [marketplace fee methodology](/methodology/marketplace-fees/) explains how each fee is read from the marketplace's own page and dated.

## Why is the fee not exactly 15 percent?

Because Steam works in whole cents. The fee for a seller amount `r`, counted in cents, is:

`fee(r) = max(1, floor(0.05 × r)) + max(1, floor(0.10 × r))`

In words: take 5 percent of the seller amount and round it down, but never less than one cent. Do the same with 10 percent. Add the two. The two rates are held in the site's configuration, and the fee shown in the table above is the figure to trust, because it is dated.

Two effects follow:

- **Small sales pay more than the headline rate.** A seller amount of five cents gives zero cents after rounding down for the Steam part, so the one cent minimum applies. That one cent is a much larger share of five cents than 5 percent would be.
- **Not every buyer price can happen.** The buyer price is always the seller amount plus the fee, so some totals never occur. If a buyer's price falls between two reachable totals, the seller receives the lower amount.

The [Steam fee calculator](/cs2/tools/steam-fee-calculator/) applies this formula exactly, in cents, and does not use a flat percentage.

## What does the buyer pay for a given seller amount?

Here are three worked examples. They are illustrations of the formula, not live prices.

1. **The seller wants to receive 25.00 dollars.** The seller amount is 2,500 cents. The Steam part is 125 cents and the game part is 250 cents, so the fee is 375 cents. The buyer pays 28.75 dollars.
2. **The buyer pays 1.00 dollar.** Searching downward for the largest seller amount that fits, 88 cents works: 88 plus 4 plus 8 equals exactly 100 cents. The seller receives 0.88 dollars.
3. **The buyer pays 0.45 dollars.** A seller amount of 40 cents would cost the buyer 46 cents, which is too much. A seller amount of 39 cents costs 43 cents. The seller receives 0.39 dollars and the actual buyer price is 0.43 dollars.

The third example shows the rounding at work: the buyer offered 45 cents, but no seller amount produces exactly that total.

## Can you withdraw the money?

No. Money from a sale on the Community Market is paid into your [Steam Wallet](/glossary/steam-wallet/). It can be spent on Steam, including on other items on the market, but Steam does not pay it out to a bank account or card. This is why moving value out of Steam is called a [cash-out](/glossary/cash-out/) and is done by selling on a different marketplace.

This matters when you compare prices. A Steam sale that looks close to another marketplace's price is worth less if you want real money, because the proceeds stay inside Steam. The [profit calculator](/cs2/tools/profit-calculator/) adds a note when proceeds are wallet balance that cannot be cashed out.

## How do other marketplaces compare?

Other marketplaces charge their fees in different ways. Some take a percentage of the sale from the seller, some charge the buyer, and most charge a fee when you withdraw money. The [marketplaces overview](/marketplaces/) lists each one with its fees, and the table near the top of this article shows the same figures.

When you compare, ask three questions:

1. Who pays the fee, the seller or the buyer?
2. Is there a deposit or withdrawal fee on top?
3. Can you take the money out, or does it stay on the platform?

A lower sale fee does not always mean you keep more. Compare what reaches your bank account or your wallet, and compare it on the same date, because fees change and every figure on this site carries the date it was checked.

This article describes how fees work. It does not say where you should sell.

## Sources

- Steam Support, Community Market FAQ: the Steam fee, the game fee and the wallet rules. Primary source for the fee description in this article.
- Steam Subscriber Agreement: the terms for Steam Wallet funds.
- Virtual Economy Index, marketplace fees methodology: how our fee data is read and dated.
- The worked examples come from the exact formula of the [Steam fee calculator](/cs2/tools/steam-fee-calculator/).
