---
title: "How we measure Final Fantasy XIV prices"
working-title: ""
slug: "how-we-measure-final-fantasy-xiv-prices"
description: "Our Final Fantasy XIV prices are the lowest offers in four data centers, collected by players through Universalis and shown in gil, never in dollars."
type: article
status: draft
game: ffxiv
author: editorial-team
reviewer: ""
reviewed: ""
published: 
updated: 
machine-assisted: true
takeaways:
  - "Prices are offers on the market board in four data centers, one in each region."
  - "Players collect them through Universalis. A price that nobody has seen for 72 hours is left out."
  - "Everything is shown in gil, before the 5 percent that a buyer pays on top."
related-tools: []
related-items: []
related-terms:
  - crowdsourced-prices
  - data-center
  - gil
sources:
  - title: "Universalis, about"
    url: "https://universalis.app/about"
  - title: "Final Fantasy XIV Online Wiki, Market Board"
    url: "https://ffxiv.consolegameswiki.com/wiki/Market_Board"
disclosure: none
---

Every Final Fantasy XIV price on this site is an offer on the market board, shown in [gil](/glossary/gil/). For each item we take the lowest offer in four data centers, one per region, and the main figure is the median of the four. We read the prices every two hours.

## Where do the prices come from?

Square Enix does not publish market prices, so players collect them. The project [Universalis](https://universalis.app/) receives what thousands of helpers see when they open the market board, stores it and lets everybody use it. We are grateful for that work. Without it there would be no price site for this game, including this one.

Such [crowdsourced prices](/glossary/crowdsourced-prices/) have one weakness. An item gets a new price only when somebody looks at it. For popular materials that happens every few minutes. A forgotten piece of furniture may wait for days. We leave out every price that was uploaded more than 72 hours ago, and the item then has no current price for that data center.

The names, categories and item levels come from XIVAPI, a public database of the game's own data.

## Which data centers do we follow?

| Region | Data center |
|---|---|
| North America | Aether |
| Europe | Light |
| Japan | Mana |
| Oceania | Materia |

We treat each [data center](/glossary/data-center/) as one marketplace, because a player can visit all of its Worlds and buy there. The price is the lowest offer on any of them. An item page lists all four next to each other. More data centers can follow.

The main figure of an item is the median of the four prices. If one of them is far away from the others, it is not counted. Nobody can shop in all four regions, so treat the main figure as a general level and look at your own region when you want to buy.

## What about high quality?

An item in [high quality](/glossary/high-quality-item/) has better values and a price of its own, so we keep the two versions apart. The item page starts with normal quality and links to the other one.

## Is the tax included?

No. We show listed prices, as the game does. A buyer pays 5 percent more, and a seller receives up to 5 percent less. The article [Final Fantasy XIV market tax explained](/learn/final-fantasy-xiv-market-tax-explained/) has the details.

## Why are there no dollars?

Selling gil for real money is forbidden, and the only sources of an exchange rate would be websites that break the rules. We do not use them. Final Fantasy XIV items are priced in gil, the currency choice at the top of the site does not change them, and they are never added to a figure in dollars.

## Where does the price history come from?

From the day we started following the game it is our own record: the closing price of each day.

For the time before, we use the sales that Universalis has stored for the data center Light, going back up to 90 days. We take the median price of all sales of an item on a day, so a single sale at an absurd price changes nothing. Those older days are adjusted to the level of our own first price, because a sale in one data center and the median of four offers are not the same thing. We did not observe those days ourselves.

A day without a sale has no price of its own, and the chart carries the last one forward.

## How do we follow the whole market?

With an [index](/glossary/index/), the VEI FFXIV 100. It contains the 100 items and versions with the most gil traded and is weighted by that value. The rules are on the page [VEI FFXIV 100: methodology](/methodology/ffxiv-100/).

These are the largest ten at the last monthly selection:

{{table:index-constituents:ffxiv-100:10}}

Because it is calculated in gil, the index also shows whether gil itself is losing value. When nearly all items become more expensive at once, the items have hardly all become better.

## What can go wrong?

- **An offer is not a sale.** Somebody can ask 50,000,000 gil for a loaf of bread. If it is the only offer, it is the lowest one. Comparing it with the price history helps.
- **Empty shelves.** When all cheap offers have been bought, the lowest price jumps although nothing else has changed. A price more than twice the last daily close, or less than half of it, is not used right away.
- **Few helpers.** On a quiet data center fewer players upload what they see. Prices from Materia are older on average than those from Aether.
- **A new patch.** In the first hours prices change faster than anybody can record them.
- **The source.** If Universalis cannot be reached, prices stop changing, and after 6 hours we no longer show them as current.

If you see a price that looks wrong, write to us through the [contact page](/contact/) and name the item, the data center and the time.

## Sources

- Universalis: how the prices are collected.
- Final Fantasy XIV Online Wiki, Market Board: how items are offered and taxed.
- FINAL FANTASY XIV © SQUARE ENIX CO., LTD. FINAL FANTASY is a registered trademark of Square Enix Holdings Co., Ltd. This site is not affiliated with Square Enix.
