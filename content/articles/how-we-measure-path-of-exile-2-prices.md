---
title: "How we measure Path of Exile 2 prices"
working-title: ""
slug: "how-we-measure-path-of-exile-2-prices"
description: "Our Path of Exile 2 prices are averages of real trades on the currency exchange, in Exalted Orbs. See how they are made and what they leave out."
type: article
status: published
game: poe2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-22
updated: 2026-12-23
machine-assisted: true
takeaways:
  - "A price is the average of what was really paid in the last full hour in which the item was traded."
  - "Everything is in Exalted Orbs. Trades for Divine Orbs are converted at the rate of the same hour."
  - "Only the current challenge league counts, from its first full day on."
related-tools: []
related-items:
  - divine-orb
  - mirror-of-kalandra
  - hinekoras-lock
  - fracturing-orb
related-terms:
  - exalted-orb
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

Say 100 runes were sold in one hour, and a Divine Orb cost 300 Exalted Orbs.

| Sold | Paid | In Exalted Orbs |
|---|---|---|
| 10 runes | 30 Exalted Orbs | 30 |
| 90 runes | 1 Divine Orb | 300 |
| **100 runes** | | **330, so 3.30 each** |

The numbers of each hour come from Grinding Gear Games, the publisher. They hold totals only, with no names and no offers that nobody accepted. We count in [Exalted Orbs](/glossary/exalted-orb/) because most things in this game are paid with them.

## Why does nearly everything rise?

Players find more Exalted Orbs every day, so each one buys less. The Divine Orb shows it best:

{{chart:item:divine-orb:90-days}}

If an item rose as much as the [Divine Orb](/glossary/divine-orb/), it has only kept up.

## What should you know?

- **Age.** We look back up to 24 hours. An item nobody traded in that time has no price.
- **League.** Prices are from the current [challenge league](/glossary/challenge-league/). Standard, Hardcore and private leagues have their own.
- **History.** Days before we started come from the same public data, one hour a day, scaled to join our own prices.
- **Few trades.** An item traded twice a day can jump. Look at the graph before you trust one price.
- **Not here.** Weapons, armour and jewellery are not on the exchange. There are no dollar prices, because the game does not allow items to be sold for money.

Does a price look wrong? [Tell us](/contact/) the item and the time. This site is not affiliated with or endorsed by Grinding Gear Games in any way.
