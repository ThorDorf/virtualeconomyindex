---
title: "Case expected value and return: methodology"
slug: "case-expected-value"
description: "How we calculate the expected value, return on investment and chance of profit of one Counter-Strike 2 case opening, with every input and edge case."  # 120 to 155 characters
type: methodology
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-22
machine-assisted: true
metric: case-expected-value
changelog:
  - date: 2026-12-22
    change: "The share of contents with a price counts variants by their chance, with a minimum for every rarity"
  - date: 2026-12-18
    change: "First publication"
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

The expected value of a Counter-Strike 2 case is the average reference price of the item one opening yields, weighted by the published odds of each outcome, and return on investment compares that average with the cost of opening.

## Formula

`ExpectedValue = Σ over tiers [ P(tier) × mean over items in the tier of ItemValue ]`

`ItemValue = Σ over exteriors [ P(exterior) × ( P(StatTrak) × StatTrakPrice + (1 − P(StatTrak)) × NormalPrice ) ]`

`Cost = case reference price + key price`

`ReturnOnInvestment = (ExpectedValue − Cost) ÷ Cost`

`ChanceOfProfit` is the total probability of the outcomes whose price exceeds Cost.

Items within a tier are equally likely. Cases that need no key use a key price of 0. Thresholds can change; every change is listed in the change log.

## Inputs and sources

**Tier probabilities.** Mil-Spec 79.92 percent, Restricted 15.98 percent, Classified 3.20 percent, Covert 0.64 percent and rare special item 0.26 percent, all published odds. The probability of StatTrak is 10 percent, published odds, where the case offers StatTrak.

**Exterior probabilities.** This is our model. A raw float is drawn from five bands: Factory New 3 percent, Minimal Wear 24 percent, Field-Tested 33 percent, Well-Worn 24 percent and Battle-Scarred 16 percent, uniform inside each band. The raw float is then mapped as `minimum + raw × (maximum − minimum)` for the float range of the item. The probability of an exterior is the share of draws that land in it.

**Prices.** All prices are reference prices, the median of the lowest asks across marketplaces with a current price (see [Reference price](/methodology/reference-price/)).

**Cost.** The cost is the case reference price plus the key price, which is `{{key-price}}`. The key price comes from configuration.

## Edge cases

- A variant without a reference price uses its last daily close if that close is up to 7 days old.
- Otherwise the variant is excluded, and its probability is spread over the other variants of the same item.
- An expected value is shown only when our prices cover at least 90 percent of all openings and at least 50 percent of the openings of every single rarity. Each variant counts by its chance, so a missing knife weighs little in the first share and fully in the second. The case page states how much is covered.
- Containers with different mechanics, such as sealed terminals, show their contents without an expected value.
- Prices move, so expected value and return on investment change with every recalculation. The case pages show the time of the data.

Expected value is a long-run average and most openings return less than the cost.

## Worked example

Illustrative example: the tier means are 0.40, 2.10, 9.50, 48.00 and 620.00 dollars. Expected value = 0.7992×0.40 + 0.1598×2.10 + 0.032×9.50 + 0.0064×48.00 + 0.0026×620.00 = 2.88. A case at 0.90 plus a key at 2.49 costs 3.39. Return on investment = (2.88 − 3.39) ÷ 3.39 = −15.1 percent. These numbers are round examples, not current prices.

## Change log

2026-12-22: The share of contents with a price counts variants by their chance instead of their number, and every rarity needs prices for at least half of its openings.

2026-12-18: First publication

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Data freshness](/methodology/data-freshness/)
- [Index rules](/methodology/index-rules/)
