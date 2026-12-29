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
  - minimal-wear
  - field-tested
  - well-worn
  - battle-scarred
sources:  # at least 2 entries
  - title: "Steam Community Market"  # primary source: the marketplace run by Valve, where each wear is listed as its own item
    url: "https://steamcommunity.com/market/"
  - title: "Counter-Strike 2 on Steam"  # primary source: the game's store page
    url: "https://store.steampowered.com/app/730/CounterStrike_2/"
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

{{pair:bowie-knife-crimson-web/field-tested:bowie-knife-crimson-web/battle-scarred}}

The same knife, and the scratched one costs {{times:bowie-knife-crimson-web/battle-scarred:bowie-knife-crimson-web/field-tested}} times as much. Wear sets the price of a skin, but not always the way you think.

Every copy gets a number between 0 and 1 when it is made. That number is its float, and it decides which of five names it carries.

{{figure:wear-scale}}

It never changes. You can play a thousand matches and your skin will not get a single scratch.

## Clean can be worth a lot

{{pair:glock-18-sand-dune/battle-scarred:glock-18-sand-dune/factory-new}}

This is about the plainest skin there is. A clean one costs {{times:glock-18-sand-dune/factory-new:glock-18-sand-dune/battle-scarred}} times as much as a worn one.

The reason is in the numbers. Factory New ends at 0.07, and no Sand Dune is made below 0.06. Almost none fit in between.

## Some skins are never clean

{{pair:ak-47-redline/field-tested:ak-47-redline/minimal-wear}}

There is no Factory New Redline. Every skin has its own lowest and highest float, and the Redline starts at 0.10, where Factory New has already ended. So Minimal Wear is the best there is, and it costs {{times:ak-47-redline/minimal-wear:ak-47-redline/field-tested}} times as much as a Field-Tested one.

Look up how clean your skin can get in the [float range tool](/cs2/tools/float-ranges/).
