---
title: "How the VEI CS2 100 index is built"  # H1 of the page; 36 characters
working-title: "How the VEI CS2 100 index is built"  # the title equals entry 10 of specification section 9.3
slug: "how-the-vei-cs2-100-index-is-built"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "The VEI CS2 100 is a Counter-Strike 2 skin index that tracks the largest weapons, knives and gloves by listed market value. See how it is built."  # 120 to 155 characters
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
  - "The VEI CS2 100 follows 100 Counter-Strike 2 weapon skins, knives and gloves, chosen by listed market capitalisation and weighted by it, with no weight above 5 percent."
  - "The index starts at 1,000.00 on its base date, closes daily at 00:00 Coordinated Universal Time and is rebalanced on the first day of each month."
  - "A daily close is never revised silently: any correction is dated on the methodology page, so a published value can be cited with its date."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - inventory-value
related-items: []  # optional list of item slugs, unknown slug fails the build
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

The VEI CS2 100 is a Counter-Strike 2 skin index: one number that follows the 100 largest weapon skins, knives and gloves, weighted by listed market capitalisation. It started at 1,000.00 on its base date, and its last daily close is {{index-value:cs2-100}} as of {{as-of}}.

## What is the VEI CS2 100?

An [index](/glossary/index/) is one number that tracks the combined price movement of a fixed set of items. The Virtual Economy Index CS2 100, written VEI CS2 100, applies that idea to Counter-Strike 2 (CS2). Instead of checking a hundred prices one by one, you read a single value and see whether the group moved up or down.

The value is built from the [reference price](/methodology/reference-price/) of each constituent, which is the median of the lowest asks across marketplaces. The index does not use a single marketplace, and it does not use the price of one lucky sale.

The current value and its history are on the [VEI CS2 100 index page](/indexes/cs2-100/). The value on this page is the last daily close:

{{index-value:cs2-100}}

The line above shows the last daily close of the index, as of {{as-of}}.

The chart below shows how the index moved over the last 90 days:

{{chart:index:cs2-100:90-days}}

You see the daily closes of the VEI CS2 100 for the past 90 days, as of {{as-of}}.

## Which items are in it and why?

The index holds 100 variants of weapon skins, knives and gloves. Containers, stickers, agents, charms and Souvenir variants are left out, so the index describes the market for the items players equip, not the market for items that are opened or applied.

An item can have several variants, such as different wear levels or a StatTrak version. At most one variant per item is included: the one with the highest listed market capitalisation. That keeps one popular design from filling many places.

A variant can only enter if it passes three tests:

- it has a current price on at least 3 eligible marketplaces on at least 25 of the last 30 days;
- its reference price is at least 5.00 dollars;
- its liquidity score is at least 50, which means it trades often enough for its price to mean something.

Among the variants that pass, the top 100 by 30 day median listed market capitalisation are selected. Listed market capitalisation is the reference price multiplied by the number of copies listed for sale. It measures listed supply, not every copy that exists, because total supply is not available from permitted sources. The full rules are on the [VEI CS2 100 methodology page](/methodology/cs2-100/).

The table below shows the ten largest constituents:

{{table:index-constituents:cs2-100:10}}

You see the ten largest constituents of the VEI CS2 100 with their weights and prices, as of {{as-of}}.

## How are the weights set?

Weights are proportional to listed market capitalisation, so a variant with a larger listed value counts for more. If weights followed capitalisation alone, a few items could dominate the index. To prevent that, no constituent may hold more than 5 percent. The excess of any weight above the cap is shared among the other constituents in proportion to their weights, and this repeats until no weight exceeds the cap.

Weights are fixed at each rebalance. Between rebalances, the value of the index is the value at the last rebalance multiplied by the weighted average of price ratios:

`Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )`

Here `r` is the last rebalance, `w_i` is the weight of constituent i fixed at that point, and `P_i` is its reference price. A constituent whose price rises faster than the others therefore gains influence until the next rebalance, because the formula follows prices and does not reset weights on the way.

A worked example with round numbers is on the methodology page. It is an illustration, not real data.

## When is the daily close and when is the index rebalanced?

The value is recalculated every hour, and hourly values are labelled indicative. The [daily close](/glossary/daily-close/) is the value at 00:00 Coordinated Universal Time, using the last valid price of each constituent before that moment.

Before a close becomes final, it passes a quality gate: most constituents must be priced, several source marketplaces must be live, and the daily change must stay under a set limit. A close that fails the gate is provisional until it is approved.

The index is rebalanced on the first day of each month at 00:00, using data up to the previous close. At that point the constituents and the weights are chosen again, and the index continues from its own value, so there is no jump caused by the change.

Two edge cases matter:

- A constituent without a reference price keeps its last price for up to 7 days. After that it is removed, and its weight is spread over the rest at that day's close.
- A daily close is never revised except through a dated correction on the methodology page.

These rules are shared by every index on the site, and the [index rules page](/methodology/index-rules/) lists them in one place. Other indexes, such as the case index, are on the [indexes overview](/indexes/).

## How can you cite it?

Cite the daily close, not an hourly value, and always give its date. The site offers a ready sentence in the "Cite this" box of the [VEI CS2 100 page](/indexes/cs2-100/). It has this form:

> Virtual Economy Index, VEI CS2 100, close of {{as-of}}: {{index-value:cs2-100}}. https://virtualeconomyindex.com/indexes/cs2-100/ (Creative Commons Attribution 4.0)

The daily closes can be downloaded as a CSV file, free with attribution under the Creative Commons Attribution 4.0 licence. If you write about the index, link to the index page so readers can see the current value and the method.

The index describes what happened to a set of prices. It says nothing about what will happen next, and it is not a recommendation to buy or sell anything. If you want to see how your own items compare, the [inventory value calculator](/cs2/tools/inventory-value/) values a public Steam inventory at reference prices.

## Sources

- Virtual Economy Index, VEI CS2 100: methodology: constituents, eligibility, weights and rebalancing.
- Virtual Economy Index, index rules: the formula, the daily close and the quality gate shared by every index.
- Virtual Economy Index, reference price: the price every constituent is measured by.
- Every value on this page is read from the site's own data and is dated in the sentence that follows it.
