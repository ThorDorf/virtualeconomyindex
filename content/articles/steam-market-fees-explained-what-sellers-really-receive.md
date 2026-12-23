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
updated: 2026-12-23
machine-assisted: true
takeaways:
  - "Steam adds its fee on top of the amount the seller receives, so the buyer's price is higher than the seller's proceeds."
  - "The fee is two parts, each rounded down to whole cents with a one cent minimum, so cheap items pay a larger share than expensive ones."
  - "Proceeds from a Steam Community Market sale stay in the Steam Wallet, so compare marketplaces by what you can actually withdraw."
related-tools:
  - steam-fee-calculator
related-items: [ak-47-slate, m4a1-s-printstream, glock-18-fade]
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

When a skin sells for 28.75 dollars on Steam, the seller gets 25.00. The fee is {{fee:steam-community-market:seller}}, counted on what the seller receives and paid by the buyer on top. And the money stays in the Steam Wallet.

| Buyer pays | Steam takes | The game takes | Seller gets |
|---|---|---|---|
| $28.75 | $1.25 | $2.50 | $25.00 |
| $1.00 | $0.04 | $0.08 | $0.88 |
| $0.43 | $0.01 | $0.03 | $0.39 |
| $0.03 | $0.01 | $0.01 | $0.01 |

Type any price into the [Steam fee calculator](/cs2/tools/steam-fee-calculator/) and it does this for you, to the cent.

## Why are cheap items hit harder?

Steam rounds each part down to whole cents, but takes at least one cent for each. On a 3 cent item, two of the three cents are fees.

`fee = max(1, floor(0.05 × seller amount)) + max(1, floor(0.10 × seller amount))`

For the same reason, some prices cannot happen. No seller amount gives exactly 45 cents: 39 cents costs the buyer 43, and 40 cents costs 46.

## Can you take the money out?

No. It goes to your [Steam Wallet](/glossary/steam-wallet/) and can only be spent on Steam. To get real money you have to sell somewhere else, which is called a [cash-out](/glossary/cash-out/). So a Steam price is worth less to you than the same price on a marketplace that pays out.

## What do the others charge?

{{table:marketplace-fees}}

Look at three things: who pays, whether there is a fee for paying in or taking out, and whether you can take the money out at all. The [profit calculator](/cs2/tools/profit-calculator/) compares what you would keep on each [marketplace](/marketplaces/).

{{fee-checked:steam-community-market}} is the day we last checked the Steam fee. [How we check fees](/methodology/marketplace-fees/).
