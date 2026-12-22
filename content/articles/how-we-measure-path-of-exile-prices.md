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
related-items: []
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

Every Path of Exile price on this site is an average of trades that really took place on the currency exchange, in Chaos Orbs. We take the last full hour in which the item was traded, in the current [challenge league](/glossary/challenge-league/).

## Where do the prices come from?

From the publisher of the game. After every full hour, Grinding Gear Games makes public how much of each item was exchanged for how much of another on the [currency exchange](/glossary/currency-exchange/). We read each hour once, shortly after it appears.

The data has no names of players and no single trades, only the totals of the hour. It has no offers that nobody accepted either. What you see is what was paid.

This site is not affiliated with or endorsed by Grinding Gear Games in any way.

## How do we get one price from it?

Most items are traded for [Chaos Orbs](/glossary/chaos-orb/), for [Divine Orbs](/glossary/divine-orb/) or for both. We work in three steps:

1. The price of a Divine Orb is the number of Chaos Orbs paid in that hour divided by the number of Divine Orbs received.
2. Every trade for Divine Orbs is converted into Chaos Orbs at that price.
3. The Chaos Orbs of both kinds of trade are added up and divided by the number of items that changed hands.

An illustrative example: in one hour 10 essences are sold for 20 Chaos Orbs, and 90 for 1 Divine Orb. A Divine Orb costs 200. Together that is 220 Chaos Orbs for 100 essences, so the price is 2.20.

Large trades count for more than small ones. A trade of two other items for each other, without either orb, counts for the number traded and not for the price.

## How old can a price be?

Items that are traded all day have a price from the last full hour. For others we go back up to 24 hours. An item that nobody traded in that time has no current price, and its page says so.

The volume next to a price is the number of pieces traded in the last 24 full hours, whatever they were traded for.

## Where does the price history come from?

It has two parts. Since we started following the game, the history is our own record: one closing price for each day. For the days before that, we use the same public data and take one hour of every day, from 19:00 to 20:00 Coordinated Universal Time. We did not observe those days ourselves.

The history begins with the first full day of the league. Prices of an earlier league belong to another economy, and one line through both would show a crash that never happened. When a new league starts, the address of every item stays the same.

## Why is there no page for the Chaos Orb?

It is our unit, so its price would always be 1. How its value changes is visible from the other side, in the price of a Divine Orb and in the [VEI PoE Currency Index](/methodology/poe-currency/).

## Why are there no dollars?

Because the rules of the game do not allow items to be sold for money. Any rate would have to come from sites that break those rules, and we do not use them. The general rule is on [Prices in game gold](/methodology/prices-in-game-gold/).

## What is missing?

- **Weapons, armour and jewellery.** They are not traded on the exchange, and every one is different. An average price for them would mean nothing.
- **Trades between players** outside the exchange. They are not published.
- **Other leagues.** Standard, Hardcore and private leagues have their own prices, which we do not show.
- **Consoles.** The prices are those of the realm for personal computers.

## What can go wrong?

- **Few trades.** An item exchanged twice a day has a price made of two decisions. Look at the volume first.
- **Fast days.** At the start of a league an hour is a long time. The price can have moved before we show it.
- **Sudden jumps.** A price more than ten times the last one, or less than a tenth of it, is held back for some hours, because it is usually a mistake. If it is real, it appears late.
- **The source.** If the public data stops, prices stop changing, and after 6 hours we no longer show them as current.

If a price looks wrong, write to us through the [contact page](/contact/) and name the item and the time.

## Sources

- Grinding Gear Games, API reference: what the hourly data of the currency exchange contains.
- Grinding Gear Games, developer documentation: the conditions for using it.
