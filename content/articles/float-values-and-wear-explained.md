---
title: "Float values and wear explained"  # H1 of the page; 31 characters
working-title: ""  # the title equals entry 6 of specification section 9.3, so no longer form exists
slug: "float-values-and-wear-explained"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "A float value is a number from 0 to 1 that sets how worn a CS2 skin looks. See which float gives which wear, and how wear changes the price."  # 120 to 155 characters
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
  - "The float value is a number from 0 to 1 that sets how worn a skin looks, and it decides which of the five wear names the skin carries."
  - "Not every skin exists in every wear, because each skin has its own float range, so some wear names are missing for it."
  - "Each wear of a skin has its own price, and the float value of a skin stays the same when you use it."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - float-ranges
related-items: []  # optional list of item slugs, unknown slug fails the build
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

A float value is a number from 0 to 1 that sets how worn a Counter-Strike 2 skin looks: 0 is as clean as a skin gets, 1 is as worn as it gets. The number falls into one of five wear names, from Factory New to Battle-Scarred, and each wear name has its own price.

## What is a float value?

Every skin in Counter-Strike 2 (CS2) carries a hidden number called its [float value](/glossary/float-value/). It is a decimal between 0 and 1 and it controls how much dirt, scratches and paint loss the skin shows. A float value near 0 looks new. A float value near 1 looks beaten up.

The number has many digits, so two skins can look alike and still have different float values. This site writes a float value with four decimals when it is calculated, such as 0.0960, and with two decimals when it marks the edge of a range, such as 0.07.

Players usually do not talk about the number. They talk about the [wear](/glossary/wear/), which is the name that the number maps to. The wear name is what you see on a marketplace listing, and it is the main way that skins of the same design are told apart.

## Which float gives which wear?

The wear name follows from the float value by five fixed intervals:

| Wear | Float interval |
| --- | --- |
| Factory New | from 0.00 up to, but not including, 0.07 |
| Minimal Wear | from 0.07 up to, but not including, 0.15 |
| Field-Tested | from 0.15 up to, but not including, 0.38 |
| Well-Worn | from 0.38 up to, but not including, 0.45 |
| Battle-Scarred | from 0.45 up to and including 1.00 |

The intervals are not the same width. Field-Tested covers a large part of the scale, while Factory New covers a small one. A float value of exactly 0.1500 is Field-Tested, because the lower edge of an interval belongs to that interval.

Inside one wear name, skins still differ. A [Factory New](/glossary/factory-new/) skin with a float value close to 0.00 is cleaner than one close to 0.07, even though both carry the same name. At the other end of the scale, a [Battle-Scarred](/glossary/battle-scarred/) skin close to 1.00 is more worn than one just above 0.45. Some buyers pay attention to this difference, and the exact float value is one reason that two skins with the same name can sell at different prices.

You can enter any number in the [float range lookup](/cs2/tools/float-ranges/) to see which wear it gives.

## Why do some skins not exist in every wear?

Not every skin uses the whole scale from 0 to 1. Each skin has its own minimum and maximum float value, and a copy can only have a float value inside that range. A wear name exists for a skin only when its interval overlaps the skin's range.

Take a skin with a range from 0.10 to 0.70. No float value below 0.10 is possible, so Factory New does not exist for it. What remains is a part of Minimal Wear (0.10 to 0.15) and the full Field-Tested and Well-Worn intervals, and a part of Battle-Scarred (0.45 to 0.70). In that example, Minimal Wear covers about 8 percent of the range, Field-Tested about 38 percent, Well-Worn about 12 percent and Battle-Scarred about 42 percent. This is an illustrative example, not a real skin.

Because the range is cut at the bounds, the number of wear names for a skin can be anywhere from one to five. The item page of a skin shows a float range bar with its minimum, its maximum and the wear names available. The lookup tool does the same sum for any range you type in.

## How much does wear change the price?

Each wear of a skin is a separate variant with its own price, so the price changes from one wear name to the next. How much it changes depends on the skin and cannot be read off a rule. For many designs a cleaner wear costs more, because fewer copies are in that range of the scale and many buyers want a clean look. For some designs the effect is weaker, and a few look better when they are worn, so a cleaner wear is not always the more expensive one.

The best way to see it is to look at one skin. The table below lists the price of every variant of AK-47 | Redline, one row for each variant that exists.

{{table:variant-prices:ak-47-redline}}

The table shows the current price of each variant of AK-47 | Redline, one row for each variant, as of {{as-of}}.

The same prices can be followed over time. The chart below shows how the reference price of the item moved over the last 90 days.

{{chart:item:ak-47-redline:90-days}}

The chart shows the reference price of AK-47 | Redline over the last 90 days, as of {{as-of}}.

You can open the [AK-47 | Redline item page](/cs2/items/ak-47-redline/) to see the wear matrix with the price of every variant next to the listings of each marketplace.

Two cautions apply when you compare wear names. First, a price gap between two wear names tells you what happened, not what will happen. Second, a price is for the wear name, and the exact float value inside it can move what one particular copy is worth. The reference price of a variant describes the typical copy of that variant, not your own.

## Does float change when you use a skin?

No. The float value of a skin is fixed when the skin is created, and playing with it does not change it. Kills, rounds and matches do not wear a skin down, and the skin looks the same in the hundredth match as in the first. A StatTrak counter, which counts kills, is separate from the float value and does not affect it.

What can happen is that a new skin is made. A trade-up contract takes input skins and gives you a new one, and the new skin gets its own float value, which depends on the float values of the inputs. That is a new item, not a change to an old one. The article on [how trade-up contracts work](/learn/how-trade-up-contracts-work-in-counter-strike-2/) explains how the output float value is worked out.

If you want to know the float value of a skin you already own, the game shows it when you inspect the skin. This site does not read the float value of single copies from your inventory.

## Sources

The wear names, the five intervals and the way each wear is listed as its own item come from the Counter-Strike 2 skin system on the Steam Community Market and the Counter-Strike 2 page on Steam, both listed in the front matter. The intervals are the ones the float range lookup applies. The rule that a skin's float value stays the same when it is used is stated here as general knowledge of the game and is marked for the reviewer to check against Valve's own notes. All prices on this page are written as data codes, so they are read from the site's own data and are never typed by hand.
