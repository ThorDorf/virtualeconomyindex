---
title: "Index"
working-title: ""
slug: "index"
description: "An index is one number that tracks the combined price movement of a fixed set of Counter-Strike 2 items. It starts at 1,000.00 on its base date."
type: glossary
status: published
game: cs2
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
term: "Index"
short-definition: "An index is one number that tracks the combined price movement of a fixed set of items, chain-linked so that its value can be compared over time."
related-tools: []
related-items: []
related-terms: ["daily-close", "market-capitalisation", "reference-price"]
---

An index is one number that tracks the combined price movement of a fixed set of items, chain-linked so that its value can be compared over time.

## Explanation

Every index on the site starts at exactly 1,000.00 on its base date. After that, its value moves with the weighted changes in the reference prices of its constituents, which are the items it contains. The value is recalculated hourly. The daily close is its value at 00:00 Coordinated Universal Time and is never revised, except through a dated correction on the methodology page.

Constituents and weights follow fixed rules. The weights are reset on the first day of each month at 00:00 Coordinated Universal Time, using data up to the previous close. An item without a reference price keeps its last price for up to seven days. After that it is removed, and its weight is shared out over the rest.

The site publishes three named indexes. The VEI CS2 100 follows 100 weapon skins, knives and gloves in Counter-Strike 2. The VEI CS2 Case Index follows weapon cases with equal weights. The CS2 listed market capitalisation is not rebased, so it is measured in dollars.

An index tells you how a set of items moved. It does not tell you the price of any one item, and it cannot be bought.

The rules shared by all indexes are on the [index rules methodology page](/methodology/index-rules/).

## Example

The VEI CS2 100 index has a base date of {{index-base-date:cs2-100}}. Its last daily close is {{index-value:cs2-100}}, and its change over 30 days is {{index-change:cs2-100:30d}}.

## Related terms

- [Daily close](/glossary/daily-close/)
- [Market capitalisation](/glossary/market-capitalisation/)
- [Reference price](/glossary/reference-price/)

See it on the site: [VEI CS2 100](/indexes/cs2-100/) and [index rules methodology](/methodology/index-rules/).
