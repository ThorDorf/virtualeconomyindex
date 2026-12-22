---
title: "Expected value"
working-title: ""
slug: "expected-value"
description: "The expected value of a case is the average value of one opening, weighted by the chance of each rarity tier and by the current prices of its items."
type: glossary
status: published
game: cs2
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
term: "Expected value"
short-definition: "The expected value of a case is the average value of one opening, weighted by the chance of each rarity tier and the prices of the items in it."
related-tools: []
related-items: []
related-terms: ["return-on-investment", "drop-rate", "drop-pool"]
---

The expected value of a case is the average value of one opening, weighted by the chance of each rarity tier and the prices of the items in it.

## Explanation

To find the expected value, the site takes each rarity tier, multiplies its chance by the average value of the items in that tier, and adds the results. Items within a tier are equally likely. For a weapon with a StatTrak version, the value combines the normal and StatTrak prices, weighted by the chance of each exterior, which is the wear grade.

Prices are reference prices. A variant without a current price uses its last daily close, if that is no more than seven days old. Otherwise it is left out, and its chance is shared out over the other variants of the same item. The site shows an expected value only when its prices cover at least 90 percent of all openings and at least half of the openings of every rarity. Containers with different mechanics, such as sealed terminals, show their contents but no expected value.

The expected value is an average over very many openings. A single opening can give far more or far less than it. A few rare items can move the average a great deal.

The method is on the [case expected value methodology page](/methodology/case-expected-value/).

## Example

The table below shows the expected value and the return on investment of every case on the site, with the prices used to calculate them.

{{table:case-returns}}

## Related terms

- [Return on investment](/glossary/return-on-investment/)
- [Drop rate](/glossary/drop-rate/)
- [Drop pool](/glossary/drop-pool/)

See it on the site: [case expected value methodology](/methodology/case-expected-value/) and [cases](/cs2/cases/).
