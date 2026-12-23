---
title: "Float values and wear explained"  # H1 of the page; 31 characters
working-title: ""  # the title equals entry 6 of specification section 9.3, so no longer form exists
slug: "float-values-and-wear-explained"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "A float value is a number from 0 to 1 that sets how worn a CS2 skin looks. See which float gives which wear, and how wear changes the price."  # 120 to 155 characters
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
  - "The float value is a number from 0 to 1 that sets how worn a skin looks, and it decides which of the five wear names the skin carries."
  - "Not every skin exists in every wear, because each skin has its own float range, so some wear names are missing for it."
  - "Each wear of a skin has its own price, and the float value of a skin stays the same when you use it."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - float-ranges
related-items: [ak-47-redline, awp-asiimov, desert-eagle-blaze]  # optional list of item slugs, unknown slug fails the build
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - float-value
  - wear
  - factory-new
sources:  # at least 2 entries
  - title: "Steam Community Market"  # primary source: the marketplace run by Valve, where each wear is listed as its own item
    url: "https://steamcommunity.com/market/"
  - title: "Counter-Strike 2 on Steam"  # primary source: the game's store page
    url: "https://store.steampowered.com/app/730/CounterStrike_2/"
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

A float value is a number from 0 to 1 that sets how worn a Counter-Strike 2 skin looks. 0 is as clean as it gets, 1 as worn as it gets. The number decides which of five exteriors the skin has, and each exterior has its own price.

{{items:pick:ak-47-redline/minimal-wear:ak-47-redline/field-tested:ak-47-redline/well-worn:ak-47-redline/battle-scarred}}

## Which float is which exterior?

| Exterior | From | Up to |
| --- | --- | --- |
| Factory New | 0.00 | 0.07 |
| Minimal Wear | 0.07 | 0.15 |
| Field-Tested | 0.15 | 0.38 |
| Well-Worn | 0.38 | 0.45 |
| Battle-Scarred | 0.45 | 1.00 |

A float of exactly 0.15 is Field-Tested: the number on the border belongs to the more worn side. Within one exterior, copies still differ, and buyers pay more for a very low number.

## Why is there no Factory New Redline?

Each skin has its own lowest and highest float. If the lowest is above 0.07, no copy can ever be [Factory New](/glossary/factory-new/). Look up any skin in the [float range tool](/cs2/tools/float-ranges/).

## How much does wear change the price?

{{table:variant-prices:ak-47-redline}}

Every exterior is bought and sold on its own. A cleaner one usually costs more, but not always: some designs hardly show [wear](/glossary/wear/), and a few look better worn. The [page of the AK-47 | Redline](/cs2/items/ak-47-redline/) has the offers for each.

{{chart:item:ak-47-redline:90-days}}

## Does a skin wear out when you play?

No. The float is fixed when the skin is made and never changes, however many matches you play. Only a [trade-up](/learn/how-trade-up-contracts-work-in-counter-strike-2/) gives a new float, because it makes a new skin.

You see the float of your own copy when you inspect it in the game.
