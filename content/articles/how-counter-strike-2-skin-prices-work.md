---
title: "How Counter-Strike 2 skin prices work"  # H1 of the page; 37 characters
working-title: ""  # the title equals entry 1 of specification section 9.3, so no longer form exists
slug: "how-counter-strike-2-skin-prices-work"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "Counter-Strike 2 skin prices come from supply, demand, rarity, wear and where you look. Learn why prices differ and what the reference price shows."  # 120 to 155 characters
type: article  # content type of this template
status: draft  # draft until the review pass (CNT-066) sets published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-18  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
takeaways:  # exactly 3 strings
  - "A skin has no single price: each marketplace has its own, so the site shows a reference price, the median of the lowest asks."
  - "Rarity, wear, StatTrak and the exact float value all change what a variant costs, and each variant has its own price."
  - "Price history shows what happened, never what will happen: use it to see context, not to expect a result."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - float-ranges
related-items: []  # optional list of item slugs, unknown slug fails the build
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

A Counter-Strike 2 skin has no single price. Each marketplace sets its own through the asks sellers list and the bids buyers place, and rarity, wear and StatTrak move a variant up or down. To summarise all of that in one number, this site shows a reference price: the median of the lowest asks across marketplaces.

## What decides the price of a skin?

Skins are digital items that players can trade, and their prices come from the same two forces as any market: how many people want a particular item and how many copies are for sale. Skins never change how a weapon shoots. What a buyer pays for is how an item looks, how rare it is and how easy it is to find.

Several things shape that balance:

- **Supply.** Some items are plentiful because they drop often. Others are scarce because they come from a collection that no longer drops, or because only a small share of copies has a sought-after pattern or wear.
- **Demand.** Popular weapons, recognisable designs and items seen in tournaments attract more buyers. Demand can change when the game itself changes, which is why a game update can move many prices at once.
- **Condition.** The same design can cost very different amounts depending on how worn it is. More on that below.
- **Convenience and fees.** A buyer compares the full cost of getting the item, so the fees a marketplace charges and the way it pays sellers also matter.

None of this makes a price predictable. It only explains why a price is what it is at a given moment.

## Why is there more than one price for the same skin?

Counter-Strike 2 items are traded in many places. Valve runs the Steam Community Market, and independent marketplaces run their own sites. Each one has its own buyers, its own sellers, its own fees and its own rules about how a seller is paid. Money received on Steam stays in the Steam wallet, while other marketplaces may pay out in other ways. Because sellers value these payment methods differently, asking prices drift apart.

So the lowest ask for the same item can differ between marketplaces at the same minute. The [list of tracked marketplaces](/marketplaces/) shows where we collect prices, and the site tracks {{count:marketplaces}} of them as of {{as-of}}.

Each marketplace's price is recorded together with the time it was last confirmed, so that you can tell a current price from an old one.

## What is the reference price?

The reference price is our answer to the question "what does this item cost?". For each variant, we take the lowest ask on every eligible marketplace and use the median of those values. The median is the middle value, so one unusually cheap or expensive listing cannot drag the result far. Prices that are far from the others are filtered out before the median is taken, and a price that has not been confirmed recently is left out.

When only one or two marketplaces qualify, the price carries a low-confidence badge, because a median of so few values says little. When none qualifies, there is no reference price and the page shows a dash instead of a guess.

The full rules, including the outlier filter and the checks on sudden moves, are on the [reference price methodology page](/methodology/reference-price/). The same prices feed the [CS2 100 index](/indexes/cs2-100/), which follows the market as a whole instead of one item.

## How do rarity, wear and StatTrak change the price?

An item is one skin, and a variant is one tradable form of it. The same item can exist in several variants, and each has its own price.

- **Rarity.** Every skin belongs to a rarity grade, from the most common up to the rarest. As a rule, the higher the grade, the fewer copies exist and the higher the price tends to be.
- **Wear.** Every skin has a float value, a number between zero and one that sets how worn it looks. The value falls into one of the exteriors, from Factory New to Battle-Scarred. A cleaner skin often costs more, but not always: some designs look better when they are worn. Two copies in the same exterior can still differ, because a very low float value inside the range is rarer. The [float range lookup](/cs2/tools/float-ranges/) shows which exteriors exist for a given item, and the glossary explains the [float value](/glossary/float-value/) in detail.
- **StatTrak.** A StatTrak variant counts the kills made with the weapon. It is a separate variant with its own price, and it often sells at a premium over the normal version.

The AK-47 | Redline shows how this looks in practice. The table below lists every variant of the item, one row for each variant that exists.

{{table:variant-prices:ak-47-redline}}

The table shows the current price of every AK-47 | Redline variant, as of {{as-of}}.

You can open the [AK-47 | Redline item page](/cs2/items/ak-47-redline/) to see these prices next to each marketplace's own listing.

## Where can you see the price history?

Every item page keeps a history of the reference price, and the chart can be switched between ranges. History helps you see whether a price is steady, whether it moved after an event and how large a move was compared with the usual swings of that item.

{{chart:item:ak-47-redline:90-days}}

The chart shows the reference price of AK-47 | Redline over the last 90 days, as of {{as-of}}.

For the whole market at once, the [biggest gainers](/cs2/movers/gainers/) page lists items whose reference price rose the most over a chosen period, and a matching page lists the losers. These lists describe what already happened. They say nothing about what comes next.

Our collection started on a given day, so a history never reaches further back than that. The site does not guess earlier values.

## Sources

The description of how skins are traded comes from the Steam Community Market and the Counter-Strike 2 page on Steam, both listed in the front matter of this article. All prices on this page are written as data codes, so they are read from the site's own data and are never typed by hand. The method behind the reference price is on the [methodology page](/methodology/reference-price/).

This is information, not financial advice.
