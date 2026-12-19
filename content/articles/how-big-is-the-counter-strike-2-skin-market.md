---
title: "How big is the Counter-Strike 2 skin market?"  # H1 of the page; 44 characters
working-title: ""  # the title equals entry 9 of specification section 9.3, so no longer form exists
slug: "how-big-is-the-counter-strike-2-skin-market"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "See how much the Counter-Strike 2 skin market is worth, what the number measures, which categories hold the most value and why sites disagree."  # 120 to 155 characters
type: article  # content type of this template
status: draft  # draft until the review pass (CNT-066) sets published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-19  # YYYY-MM-DD of first publication
updated: 2026-12-19  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
takeaways:  # exactly 3 strings
  - "The market is measured as listed market capitalisation: the reference price of every variant multiplied by the number of copies listed for sale."
  - "The figure covers listed supply, not every item in existence, because the total number of items is not available from permitted sources."
  - "Other sites publish different numbers because they count different things, use different prices and measure on different days."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - inventory-value
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - market-capitalisation
  - reference-price
  - liquidity
sources:  # at least 2 entries
  - title: "Steam Community Market"  # primary source: the marketplace run by Valve
    url: "https://steamcommunity.com/market/"
  - title: "Counter-Strike 2 on Steam"  # primary source: the game's store page
    url: "https://store.steampowered.com/app/730/CounterStrike_2/"
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The Counter-Strike 2 (CS2) skin market is worth {{market-capitalisation:cs2}} as of {{as-of}}, measured as listed market capitalisation: the reference price of every variant multiplied by the copies listed for sale. That is the value of what is on offer, not of every item that exists.

## How large is the market today?

The headline number on this site is the listed market capitalisation of CS2 items. It is recalculated whenever prices are refreshed, so it moves all day. Right now it reads {{market-capitalisation:cs2}}, observed at {{as-of}}.

{{market-capitalisation:cs2}}

The figure above is the current listed market capitalisation of all Counter-Strike 2 items, as of {{as-of}}.

The same number is kept as a daily series on the [CS2 market capitalisation index page](/indexes/cs2-market-capitalisation/), and the [CS2 market size statistics page](/statistics/cs2-market-size/) collects it with the related figures that other sites and journalists tend to quote.

## What exactly does this number measure?

It measures listed supply, not all items. For each variant, the site takes the reference price, which is the median of the lowest asks across eligible marketplaces, and multiplies it by listed supply. Listed supply is the median of the daily listings total over the last 7 days. The value of the whole game is the sum over every variant that has a reference price from at least 2 eligible marketplaces. The full rules are on the [market capitalisation methodology page](/methodology/market-capitalisation/), and the [reference price page](/methodology/reference-price/) explains how the price itself is calculated.

This has consequences worth knowing:

- **Items that nobody lists are not counted.** Many items sit in inventories and never reach a marketplace. The total number of items in existence is not available from permitted sources, and the site does not guess one. For that reason the interface label is "Listed market capitalisation".
- **A variant with a thin price is left out.** A variant with a reference price from fewer than 2 eligible marketplaces does not enter the game total.
- **An item listed twice is counted twice.** If the same item is for sale on two marketplaces, both listings add to the supply. This is a known limit of the metric.
- **A price move changes the value even if nothing is traded.** The figure follows prices, so a market with very few sales can still show a large total.

The glossary entry for [market capitalisation](/glossary/market-capitalisation/) gives the short definition if you want the idea without the detail.

## Which categories hold the most value?

Skins are grouped into categories such as rifles, pistols, knives, gloves and cases. The value is not spread evenly across them. A small number of expensive items, in particular rare knives and gloves, can weigh as much as thousands of cheap ones, while the cheapest categories hold many copies at low prices. Counting items and counting value therefore give very different pictures of the same market.

{{table:capitalisation-by-category}}

The table shows the listed market capitalisation of each category, split from the total above, as of {{as-of}}.

Read the table together with the price level of the category. A category with a large value and few listed copies is carried by high prices. A category with a large value and many copies is carried by volume. Neither tells you how easy it is to sell an item, which is a separate question that the glossary covers under [liquidity](/glossary/liquidity/).

## How has it changed?

A single number says little without a history. The chart shows the listed market capitalisation over the last 90 days.

{{chart:market-capitalisation:cs2:90-days}}

The chart shows the listed market capitalisation of CS2 items for the last 90 days, as of {{as-of}}.

Two forces move this line. Prices change, and so does the number of copies listed. A game update that adds a new case or changes how items are obtained can shift both at once. The line describes what has already happened and says nothing about what comes next. Our history starts on {{first-observation-date}}, the day of our first price observation, and the site does not fill earlier dates with estimates.

If you would rather follow the market through a basket of items than through its total, the [CS2 100 index](/indexes/cs2-100/) tracks the largest items by value and is built from the same prices.

## Why do other sites publish different numbers?

You will find several different totals for the CS2 market, and most of the gaps have ordinary causes:

- **Different scope.** Some sites count only items listed on one marketplace, some count only skins, and some include cases, stickers and other items.
- **Different prices.** One site may use the Steam Community Market price, another the lowest price anywhere, and a third an average of recent sales. Prices differ between marketplaces at the same minute, so the choice changes the total. Here we use the median of the lowest asks.
- **Different supply.** A total that uses the number of items that exist is a different measure from one that uses the number listed. Without a public count of existing items, any such total is an estimate.
- **Different dates.** The market moves daily. Two figures written a week apart are not comparable, which is why every figure here carries the time it was observed.

When you compare two numbers, first check what each one counts, which price it uses and when it was taken. Our own figure is always shown with its method and time, so you can place it next to any other. To see how a single inventory fits into the whole, the [inventory value tool](/cs2/tools/inventory-value/) values a public Steam inventory at the same reference prices.

## Sources

The description of how skins are traded comes from the Steam Community Market and the Counter-Strike 2 page on Steam, both listed in the front matter of this article. Every figure on this page is written as a data code, so it is read from the site's own data and is never typed by hand. The calculation is described on the [market capitalisation methodology page](/methodology/market-capitalisation/).

This is information, not financial advice.
