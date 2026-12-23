---
title: "How we measure Path of Exile prices"
working-title: ""
slug: "how-we-measure-path-of-exile-prices"
description: "Our Path of Exile prices are averages of real trades on the currency exchange, in Chaos Orbs. See how they are calculated and what they cannot show."
type: article
status: draft
game: poe
author: editorial-team
reviewer: ""
reviewed: ""
published: 
updated: 
machine-assisted: true
takeaways:
  - "Prices are averages of real trades in the last full hour in which the item was traded."
  - "Everything is in Chaos Orbs. Trades for Divine Orbs are converted at the rate of the same hour."
  - "Prices are those of the current challenge league, and its history starts with the first full day."
related-tools: []
related-items: [divine-orb, mirror-of-kalandra]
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

Every Path of Exile price here is what players really paid on the in-game currency exchange, in Chaos Orbs. It is the average of the last full hour in which the item was traded.

{{items:most-expensive:currency:3}}

| Question | Answer |
|---|---|
| Source | Grinding Gear Games, which publishes the totals of every full hour |
| League | Only the current [challenge league](/glossary/challenge-league/), from its first full day, on personal computers |
| Unit | [Chaos Orbs](/glossary/chaos-orb/). Trades for [Divine Orbs](/glossary/divine-orb/) are converted at the rate of the same hour |
| Oldest price we show | 24 hours |
| Volume | Pieces traded in the last 24 full hours |
| Older history | One hour of every day, 19:00 to 20:00 Coordinated Universal Time |

## How do two kinds of trade become one price?

An example: 10 essences are sold for 20 Chaos Orbs and 90 for 1 Divine Orb, which costs 200. Together that is 220 Chaos Orbs for 100 essences, or 2.20 each.

The Chaos Orb has no page of its own, because its price would always be 1. The [Currency Index](/methodology/poe-currency/) shows how its value moves.

## When should you be careful?

- **Few trades:** a price can be two people's decision.
- **The start of a league:** an hour is a long time.
- **A jump of more than ten times** is held back for some hours, because it is usually a mistake.

Weapons and armour, trades outside the exchange and other leagues are missing. There are [no dollar prices](/methodology/prices-in-game-gold/), because items cannot be sold for money within the rules. If the source stops, we stop showing its prices as current after 6 hours.

Prices are on the [Path of Exile pages](/poe/). Seen a wrong price? [Tell us](/contact/) the item and the time.

This site is not affiliated with or endorsed by Grinding Gear Games in any way.
