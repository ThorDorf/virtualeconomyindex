---
title: "How big is the Counter-Strike 2 skin market?"  # H1 of the page; 44 characters
working-title: ""  # the title equals entry 9 of specification section 9.3, so no longer form exists
slug: "how-big-is-the-counter-strike-2-skin-market"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "See how much the Counter-Strike 2 skin market is worth, what the number measures, which categories hold the most value and why sites disagree."  # 120 to 155 characters
type: article  # content type of this template
status: published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-19  # YYYY-MM-DD of first publication
updated: 2026-12-23  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
takeaways:  # exactly 3 strings
  - "The market is measured as listed market capitalisation: the reference price of every variant multiplied by the number of copies listed for sale."
  - "The figure covers listed supply, not every item in existence, because the total number of items is not available from permitted sources."
  - "Other sites publish different numbers because they count different things, use different prices and measure on different days."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - inventory-value
related-items: [awp-dragon-lore, m4a4-howl]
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

All Counter-Strike 2 skins, cases and stickers for sale right now are worth {{market-capitalisation:cs2}} together. That counts what is on offer, not the many items that sit in inventories.

{{chart:market-capitalisation:cs2:90-days}}

## Where is the value?

{{table:capitalisation-by-category}}

A few rare knives and gloves can weigh as much as thousands of cheap skins.

{{items:most-expensive:all:3}}

## How is it counted?

For every skin in every exterior we multiply the [reference price](/methodology/reference-price/) by the number of copies for sale, and add it all up. Three things follow:

- Items nobody sells are not counted. Nobody outside Valve knows how many there are.
- A copy listed on two marketplaces is counted twice.
- When prices rise, the total rises, even if nothing is sold.

Items priced on fewer than two marketplaces are left out. The full rules are in the [method](/methodology/market-capitalisation/).

## Why do other sites say something else?

- **They count other things:** one marketplace, or only skins.
- **They use other prices.** Steam prices are higher than most.
- **They guess the number of items that exist** instead of counting those for sale.
- **They measured on another day.**

So check what a number counts before you compare it with ours. The daily figures are on the [market value page](/indexes/cs2-market-capitalisation/), and journalists find them with sources under [CS2 market size](/statistics/cs2-market-size/).

How much of it is yours? The [inventory value tool](/cs2/tools/inventory-value/) adds up a public Steam inventory.

This is information, not financial advice.
