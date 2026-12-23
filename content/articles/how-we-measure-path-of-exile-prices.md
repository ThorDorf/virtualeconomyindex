---
title: "How we measure Path of Exile prices"
working-title: ""
slug: "how-we-measure-path-of-exile-prices"
description: "Our Path of Exile prices are averages of real trades on the currency exchange, in Chaos Orbs. See how they are calculated and what they cannot show."
type: article
status: published
game: poe
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-23
updated: 2026-12-23
machine-assisted: true
takeaways:
  - "A price is the average of real trades in the last full hour in which the item was traded."
  - "Everything is in Chaos Orbs. Trades for Divine Orbs are converted at the rate of the same hour."
  - "Only the current challenge league counts."
related-tools: []
related-items:
  - divine-orb
  - mirror-of-kalandra
  - hinekoras-lock
  - fracturing-orb
related-terms:
  - chaos-orb
  - divine-orb
  - challenge-league
sources:
  - title: "Grinding Gear Games, API reference, Currency Exchange"
    url: "https://www.pathofexile.com/developer/docs/reference"
  - title: "Grinding Gear Games, developer documentation"
    url: "https://www.pathofexile.com/developer/docs"
disclosure: none
---

A price is what players paid on average on the in-game [currency exchange](/glossary/currency-exchange/), in the last full hour with a trade. One Divine Orb: {{price:divine-orb}}.

## From trades to one price

Say 100 essences were sold in one hour, and a Divine Orb cost 200 Chaos Orbs.

| Sold | Paid | In Chaos Orbs |
|---|---|---|
| 10 essences | 20 Chaos Orbs | 20 |
| 90 essences | 1 Divine Orb | 200 |
| **100 essences** | | **220, so 2.20 each** |

The numbers of each hour come from Grinding Gear Games, the publisher. They hold totals only, with no names and no offers that nobody accepted.

## What should you know?

- **Age.** We look back up to 24 hours. An item nobody traded in that time has no price.
- **League.** Prices are from the current [challenge league](/glossary/challenge-league/) on PC. Standard, Hardcore, private leagues and consoles have their own.
- **History.** Days before we started come from the same public data, one hour a day, scaled to join our own prices.
- **Few trades.** An item traded twice a day can jump. Look at the graph before you trust one price.
- **Big jumps.** A price ten times the last one is held back for some hours, because it is usually a mistake.
- **Not here.** Weapons, armour and jewellery are not on the exchange. There are no dollar prices, because the game does not allow items to be sold for money.

{{chart:item:divine-orb:90-days}}

Does a price look wrong? [Tell us](/contact/) the item and the time. This site is not affiliated with or endorsed by Grinding Gear Games in any way.
