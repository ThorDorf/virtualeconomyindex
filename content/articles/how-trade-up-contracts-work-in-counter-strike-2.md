---
title: "How trade-up contracts work in Counter-Strike 2"  # H1 of the page; 47 characters
working-title: ""  # the title equals entry 5 of specification section 9.3, so no longer form exists
slug: "how-trade-up-contracts-work-in-counter-strike-2"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "A trade-up contract swaps ten skins of one rarity for one skin of the next rarity up. Learn the rules, the odds and how the result's float is set."  # 120 to 155 characters
type: guide  # content type of this template
status: published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # filled by the review pass
reviewed: ""  # filled by the review pass
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-23  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text
takeaways:  # exactly 3 strings
  - "A trade-up contract exchanges ten skins of one rarity grade for one skin of the next grade, and the result can only come from the collections of the skins you put in."
  - "Each collection's chance is its share of the ten inputs, split equally between that collection's skins at the next grade, so you can work out every outcome before you commit."
  - "Check the odds, the output float and the price of every outcome first: the contract cannot be undone, and the result may be worth less than the inputs."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - float-ranges
related-items: [ak-47-vulcan, m4a4-neo-noir, m4a1-s-cyrex]
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - trade-up-contract
  - float-value
  - rarity-grade
sources:  # at least 2 entries, primary sources first
  - title: "Counter-Strike 2 update notes of October 2025 (Valve, Steam News)"  # primary source: Valve's own release notes
    url: "https://store.steampowered.com/news/app/730/view/516350567072662004"
  - title: "Counter-Strike 2 on Steam"  # primary source: the game's store page
    url: "https://store.steampowered.com/app/730/CounterStrike_2/"
  - title: "Counter-Strike 2 update notes (Valve)"  # primary source: Valve's update archive
    url: "https://www.counter-strike.net/news/updates"
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

A trade-up contract turns ten skins of one rarity grade into one skin of the next grade up. The game draws the result from the collections of the skins you put in, and you cannot undo it.

{{items:pick:ak-47-vulcan:m4a4-neo-noir:m4a1-s-cyrex}}

Put your ten skins in the [trade-up calculator](/cs2/tools/trade-up-calculator/) and it shows every possible result, its chance and its price.

## Which skins can you use?

- Ten skins of the same [rarity grade](/glossary/rarity-grade/), below Covert.
- All StatTrak or none. StatTrak in gives StatTrak out.
- No Souvenir skins.

**Since October 2025** there is a second kind: five Covert skins give one knife or one pair of gloves from their collections. StatTrak inputs give a StatTrak knife.

## What are your chances?

Each [collection](/cs2/collections/) counts by its share of the ten skins. Inside the collection, every skin of the next grade is equally likely.

An example with made-up prices: seven skins from collection A, three from collection B, 18 dollars together.

| Possible result | Chance | Price |
|---|---|---|
| A, first skin | 35 percent | $30 |
| A, second skin | 35 percent | $12 |
| B, first skin | 10 percent | $40 |
| B, second skin | 10 percent | $8 |
| B, third skin | 10 percent | $5 |

The average result is worth 20 dollars, 2 more than the cost. Still, 55 times in 100 you get something worth less than you put in. That is normal for a trade-up: look at the whole table, not only at the average.

## Which exterior will it have?

The float is calculated, not drawn. Take the average [float value](/glossary/float-value/) of your ten skins and place it in the range of the result:

**Lowest float of the result + average × (highest − lowest)**

With an average of 0.12 and a range from 0.00 to 0.80 you get 0.0960, which is Minimal Wear. So clean skins in, clean skin out. The ranges are in the [float range tool](/cs2/tools/float-ranges/).

## Before you confirm

1. Check that all ten are the right grade, exterior and collection.
2. Look at the worst result and ask if you can live with it.
3. Take the seller fee off the price if you want to sell the result.
4. Check that the result has buyers. A skin with few offers can take long to sell.
5. Ignore anyone who offers to do it for you. Nobody can promise a result.

Valve can change the rules, as it did in October 2025. This is information, not financial advice.
