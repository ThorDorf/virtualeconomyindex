---
title: "How we measure EVE Online prices"
working-title: ""
slug: "how-we-measure-eve-online-prices"
description: "Our EVE Online prices are the lowest sell orders in five trade hubs, read from the publisher's own interface and shown in ISK, never in dollars."
type: article
status: draft
game: eve
author: editorial-team
reviewer: ""
reviewed: ""
published: 
updated: 
machine-assisted: true
takeaways:
  - "Prices come from the game's own data interface, not from players or guesses."
  - "We read the main stations of five trade hubs. The main figure is the median of the hubs."
  - "Everything is shown in ISK. The price is what a buyer pays, without any extra."
related-tools: []
related-items: []
related-terms:
  - trade-hub
  - market-order
  - isk
sources:
  - title: "CCP Games, EVE Swagger Interface"
    url: "https://developers.eveonline.com/"
  - title: "EVE University Wiki, Trade hubs"
    url: "https://wiki.eveuniversity.org/Trade_hubs"
  - title: "EVE Online support, Broker Fee and Sales Tax"
    url: "https://support.eveonline.com/hc/en-us/articles/203218962-Broker-Fee-and-Sales-Tax"
disclosure: none
---

Every EVE Online price on this site is a sell order that was open when we last looked, shown in [ISK](/glossary/isk/). We read the five largest [trade hubs](/glossary/trade-hub/) every two hours and take the cheapest order in the main station of each. The main figure of an item is the median of the five.

## Where do the prices come from?

From CCP Games, the publisher. It runs a public interface, the EVE Swagger Interface, through which anybody can read all open orders of a region. That puts EVE Online in a rare position: we do not depend on players who upload what they see, and no order is missing.

The same interface gives the number of units traded per day in each region and the average price of the day. We use those for the history and for the index.

## Which stations do we read?

| Hub | Region | Station |
|---|---|---|
| Jita | The Forge | Jita IV, Moon 4, Caldari Navy Assembly Plant |
| Amarr | Domain | Amarr VIII (Oris), Emperor Family Academy |
| Dodixie | Sinq Laison | Dodixie IX, Moon 20, Federation Navy Assembly Plant |
| Rens | Heimatar | Rens VI, Moon 8, Brutor Tribe Treasury |
| Hek | Metropolis | Hek VIII, Moon 12, Boundless Creation Factory |

Orders elsewhere in the same region are left out, even if they are cheaper. A pilot in the hub would have to fly there to pick the goods up, and some of those stations are in dangerous space.

## Which price is the main one?

For each hub we take the lowest sell order, because it answers the question what the item costs right now. Next to it we show the highest buy order, which is what you would get if you sold at once.

The main figure is the median of the hubs that have the item. If one of them is far away from the others, it is not counted. Players often use [Jita](/glossary/jita/) as their reference, and you find that price in the table on the page of each item.

## Are taxes included?

A buyer pays what the order says and nothing else. A seller receives less: the [sales tax](/glossary/eve-online-sales-tax/) of up to 7.5 percent and, for an order of their own, a [broker fee](/glossary/broker-fee/) of up to 3 percent. We do not subtract them, since they depend on the skills of the seller.

## Why are there no dollars?

Because ISK may not be sold for money. The only permitted link is [PLEX](/glossary/plex/), and it works in one direction. An exchange rate from other sources would come from websites that break the rules of the game. EVE Online prices are therefore in ISK, the currency choice at the top of the site does not change them, and they are never added to a figure in dollars.

## Where does the price history come from?

From the day we started following the game it is our own record: the closing price of each day.

For the time before, we use the daily average prices that the interface publishes for the region of Jita, going back up to 90 days. They are adjusted to the level of our own first price, because an average of the trades in one region and the median of five hubs are not the same thing. We did not observe those days ourselves.

A day without a trade has no price of its own, and the chart carries the last one forward.

## How do we follow the whole market?

With an [index](/glossary/index/), the VEI EVE 100. It holds the 100 items with the most ISK traded in the region of Jita and is weighted by that value. The rules are on the page [VEI EVE 100: methodology](/methodology/eve-100/).

The largest ten at the last monthly selection:

{{table:index-constituents:eve-100:10}}

Since it is calculated in ISK, the index also reacts when ISK itself loses value.

## What is missing?

- **PLEX.** It has been traded in a separate market for the whole game since July 2025, which we do not read yet.
- **Contracts.** Fitted ships, blueprint copies and very rare items are often sold by contract, outside the market.
- **Stations of players.** Some large markets are in stations that players built, among them one next to Jita. We leave them out because access can be restricted.
- **The time in between.** Orders change every second and we look every two hours. Before you spend billions, check the market in the game.

## What can go wrong?

- **An order is not a sale.** If the only offer for an item is absurd, it is still the lowest one. Compare it with the buy orders and the history.
- **Bought-out goods.** When somebody buys all the cheap orders, the lowest price jumps. A price more than twice the last daily close, or less than half of it, is not used right away.
- **The daily pause.** The game is offline for a short time each day around 11:00 Coordinated Universal Time. Prices do not change then.
- **The source.** If the interface cannot be reached, prices stop changing, and after 6 hours we no longer show them as current.

If you see a price that looks wrong, write to us through the [contact page](/contact/) and name the item, the hub and the time.

## Sources

- CCP Games, EVE Swagger Interface: open orders and daily trades.
- EVE University Wiki, Trade hubs: stations and regions.
- EVE Online support: tax and fees.
- © 2014 CCP hf. All rights reserved. "EVE", "EVE Online", "CCP", and all related logos and images are trademarks or registered trademarks of CCP hf. This site is not affiliated with CCP hf.
