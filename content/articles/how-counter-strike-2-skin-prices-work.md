---
title: "How Counter-Strike 2 skin prices work"  # H1 of the page; 37 characters
working-title: ""  # the title equals entry 1 of specification section 9.3, so no longer form exists
slug: "how-counter-strike-2-skin-prices-work"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "Counter-Strike 2 skin prices come from supply, demand, rarity, wear and where you look. Learn why prices differ and what the reference price shows."  # 120 to 155 characters
type: article  # content type of this template
status: published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-23  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
takeaways:  # exactly 3 strings
  - "A skin has no single price: each marketplace has its own, so the site shows a reference price, the median of the lowest asks."
  - "Rarity, wear, StatTrak and the exact float value all change what a variant costs, and each variant has its own price."
  - "Price history shows what happened, never what will happen: use it to see context, not to expect a result."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - float-ranges
related-items: [awp-asiimov, ak-47-redline, usp-s-kill-confirmed]  # optional list of item slugs, unknown slug fails the build
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - float-value
  - wear
  - stattrak
sources:  # at least 2 entries
  - title: "Steam Community Market"  # primary source: the marketplace run by Valve
    url: "https://steamcommunity.com/market/"
  - title: "Counter-Strike 2 on Steam"  # primary source: the game's store page
    url: "https://store.steampowered.com/app/730/CounterStrike_2/"
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

A Counter-Strike 2 skin has no single price. Every marketplace has its own sellers, so the same skin costs different amounts at the same minute. We show one number for it, the reference price: the middle one of the lowest prices across marketplaces.

{{items:pick:ak-47-redline:awp-asiimov:usp-s-kill-confirmed}}

## One skin, many prices

{{table:marketplace-comparison:ak-47-redline}}

Money from a sale on Steam stays in the Steam Wallet. Other [marketplaces](/marketplaces/) pay out real money, and their prices are usually lower. We follow {{count:marketplaces}} marketplaces in all, Steam included.

{{figure:reference-price}}

The middle value is not moved by one odd offer. Prices far from the others and prices that are too old are left out. With only one or two marketplaces the price is marked as uncertain, and without any we show a dash. The [method](/methodology/reference-price/) has every rule.

## What makes one skin dearer than another?

- **Supply.** A collection that is no longer given out only gets scarcer.
- **Demand.** An AK-47 is in nearly every match, so its skins have more buyers.
- **Rarity.** The higher the grade, the fewer copies.
- **[Wear](/glossary/wear/).** Cleaner usually costs more. [How it works](/learn/float-values-and-wear-explained/).
- **[StatTrak](/glossary/stattrak/).** Often dearer, [sometimes cheaper](/learn/stattrak-or-normal-how-large-is-the-price-premium/).

Here is what the last two do to a single rifle:

{{table:variant-prices:ak-47-redline}}

The [float range tool](/cs2/tools/float-ranges/) shows which exteriors a skin can have.

## How do prices move?

{{chart:item:ak-47-redline:90-days}}

An update to the game can move many prices in a day. See what [rose most](/cs2/movers/gainers/) and [fell most](/cs2/movers/losers/), or follow the whole market with the [CS2 100 index](/indexes/cs2-100/).

This is information, not financial advice.
