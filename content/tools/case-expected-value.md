---
title: "CS2 Case Expected Value and Return Calculator"
working-title: ""
slug: "case-expected-value"
description: "See the expected value, cost and return of opening a Counter-Strike 2 case at current prices, with the contents of each tier. No sign-in needed."
type: tool
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-19
updated: 2026-12-19
machine-assisted: true
related-tools:
  - profit-calculator
  - inventory-value
related-items: []
related-terms:
  - expected-value
  - return-on-investment
  - case-key
disclosure: none
---

This calculator shows what one opening of a Counter-Strike 2 case is worth on average at current prices. It gives the cost, the expected value, the return on investment and the chance of profit, with the contents of each tier. No sign-in is needed.

Expected value is a long-run average. Most individual openings return less than the cost.

## How it works

The expected value is the sum, over every tier, of the probability of the tier multiplied by the mean value of the items in that tier.

Expected value = sum over tiers of [P(tier) × mean item value in the tier].

Item value = sum over exteriors of [P(exterior) × (P(StatTrak) × StatTrak price + (1 − P(StatTrak)) × normal price)], where the StatTrak chance is 10 percent where the case offers StatTrak. Items within a tier are equally likely.

The tier probabilities are the odds the game's publisher in China announced in 2017; Valve has not published others. The 10 percent StatTrak chance is our own setting, not a published figure. The exterior probabilities come from the float bands mapped onto each item's float range.

Prices are reference prices. A variant without one uses its last daily close if that is at most 7 days old; otherwise it is left out and its probability is spread over the other variants of the same item. An expected value is shown only when prices cover at least 90 percent of all openings and at least half of the openings of every rarity.

The cost is the case price plus the key price. The key price is set in configuration, and cases that need no key cost only the case price. The return on investment is (expected value − cost) ÷ cost. The chance of profit is the total probability of outcomes priced above the cost.

Containers with different mechanics, such as sealed terminals, show their contents without an expected value until their pricing is verified.

## Worked example

Illustrative example: the five tiers have mean values of $0.40, $2.10, $9.50, $48.00 and $620.00. Using the odds in the formula, the expected value is 0.7992 × 0.40 + 0.1598 × 2.10 + 0.032 × 9.50 + 0.0064 × 48.00 + 0.0026 × 620.00 = $2.88, shown here rounded (unrounded, $2.8784).

The case costs $0.90 and the key $2.49, so the cost is $3.39. The return is ($2.8784 − $3.39) ÷ $3.39 = −15.1 percent, calculated from the unrounded expected value.

## Questions and answers

### Why is the expected value lower than the cost?

The expected value averages over many openings. Most openings are worth less than their cost, while a few rare results are worth much more.

### Does the key price change the result?

Yes. The key is part of the cost, so a higher key price lowers the return.

### Why is no expected value shown?

The calculator needs prices that cover at least 90 percent of all openings and at least half of the openings of every rarity. With fewer prices, it shows the contents without an expected value.
