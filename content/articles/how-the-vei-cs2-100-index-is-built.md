---
title: "How the VEI CS2 100 index is built"  # H1 of the page; 36 characters
working-title: "How the VEI CS2 100 index is built"  # the title equals entry 10 of specification section 9.3
slug: "how-the-vei-cs2-100-index-is-built"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "The VEI CS2 100 is a Counter-Strike 2 skin index that tracks the largest weapons, knives and gloves by listed market value. See how it is built."  # 120 to 155 characters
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
  - "The VEI CS2 100 follows 100 Counter-Strike 2 weapon skins, knives and gloves, chosen by listed market capitalisation and weighted by it, with no weight above 5 percent."
  - "The index starts at 1,000.00 on its base date, closes daily at 00:00 Coordinated Universal Time and is rebalanced on the first day of each month."
  - "A daily close is never revised silently: any correction is dated on the methodology page, so a published value can be cited with its date."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - inventory-value
related-items: [karambit-doppler, awp-asiimov, ak-47-redline]
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - index
  - daily-close
  - reference-price
sources:  # at least 2 entries
  - title: "Virtual Economy Index, VEI CS2 100: methodology"  # primary source: the rules of this index
    url: "https://virtualeconomyindex.com/methodology/cs2-100/"
  - title: "Virtual Economy Index, index rules"  # primary source: the rules shared by every index
    url: "https://virtualeconomyindex.com/methodology/index-rules/"
  - title: "Virtual Economy Index, reference price methodology"  # primary source: the price the index uses
    url: "https://virtualeconomyindex.com/methodology/reference-price/"
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

The VEI CS2 100 is one number for the Counter-Strike 2 skin market. It follows the 100 weapon skins, knives and gloves with the largest value for sale. It started at 1,000.00, and its last daily close is {{index-value:cs2-100}}.

{{chart:index:cs2-100:90-days}}

## What is in it?

{{table:index-constituents:cs2-100:10}}

A skin can enter when it:

- is for sale on at least 3 marketplaces on at least 25 of the last 30 days,
- costs at least 5.00 dollars,
- has a liquidity score of at least 50, so it is sold often enough for the price to mean something.

From those we take the 100 with the largest value for sale. Each skin counts once, in its largest version. Cases, stickers, agents, charms and Souvenir skins are left out.

## How much does each skin count?

By its value for sale, but never more than 5 percent. What is above 5 percent is shared among the others. In between two rebalances, the index moves with the prices of its 100 skins:

`index = index at the last rebalance × sum of (weight × price now ÷ price then)`

## When does it change?

| When | What happens |
|---|---|
| Every hour | A new value, only indicative |
| 00:00 Coordinated Universal Time | The [daily close](/glossary/daily-close/), the value to quote |
| First day of the month | The 100 skins and their weights are chosen again |

The change of skins never makes the index jump. A close is not changed afterwards without a dated note. A skin without a price keeps its last one for up to 7 days, then it leaves.

## How do you quote it?

Use the daily close and its date. The [index page](/indexes/cs2-100/) has a ready sentence and a file with every close, both free if you name us as the source (Creative Commons Attribution 4.0).

All rules are in the [method](/methodology/cs2-100/) and the [rules for all indexes](/methodology/index-rules/). Our other indexes are on the [indexes page](/indexes/), and the [inventory value tool](/cs2/tools/inventory-value/) shows what your own skins are worth.

This is information, not financial advice.
