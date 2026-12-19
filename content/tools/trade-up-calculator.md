---
title: "CS2 Trade-Up Calculator: Odds, Float and Profit"
working-title: ""
slug: "trade-up-calculator"
description: "Work out the odds, output float and expected profit of a Counter-Strike 2 trade-up contract with ten inputs. It is free, and no sign-in is needed."
type: tool
status: draft
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-19
updated: 2026-12-19
machine-assisted: true
related-tools:
  - float-ranges
  - case-expected-value
related-items: []
related-terms:
  - trade-up-contract
  - rarity-grade
  - float-value
disclosure: none
---

This calculator works out what a Counter-Strike 2 trade-up contract is worth before you make it. Enter ten inputs with their floats and prices, and it shows the odds of each outcome, the output float, the cost, the expected value and the profit. No sign-in is needed.

## How it works

The calculator takes ten rows. Each row has an item variant, its float within the item's range, and its price, which defaults to the reference price.

The ten inputs must meet these rules:

- all ten have the same rarity;
- all ten are StatTrak, or none of them is;
- none is a Souvenir;
- the rarity is below Covert.

[[VERIFY: whether a contract may take exactly five Covert inputs to produce a knife or gloves from the inputs' cases, a rule added in 2025]]. Until this is verified, Covert inputs are rejected, with an explanation on the page.

For each collection c, with n_c inputs and m_c items one rarity above, each of those items has the probability (n_c ÷ 10) × (1 ÷ m_c).

The output float is OutputMinimum + mean(input floats) × (OutputMaximum − OutputMinimum). [[VERIFY: whether the game first normalises each input float within its own range; a configuration switch sets which formula is used]]. The output exterior then follows the rules of the [float range lookup](/cs2/tools/float-ranges/).

The expected value is the sum, over the outcomes, of each probability multiplied by its reference price. The cost is the sum of the input prices. Profit, return on investment and chance of profit follow the [case expected value calculator](/cs2/tools/case-expected-value/).

## Worked example

Illustrative example: seven inputs come from collection A, which has 2 possible outcomes, and three come from collection B, which has 3. Each A outcome has a 35 percent chance (7 ÷ 10 × 1 ÷ 2), and each B outcome a 10 percent chance (3 ÷ 10 × 1 ÷ 3).

The mean input float is 0.12. Mapped into an outcome range from 0.00 to 0.80, it gives 0.0960, which is Minimal Wear.

The outcome prices are $30, $12, $40, $8 and $5. The expected value is 0.35 × 30 + 0.35 × 12 + 0.10 × 40 + 0.10 × 8 + 0.10 × 5 = $20.00.

The ten inputs cost 10 × $1.80 = $18.00. The profit is $2.00, the return on investment is 11.1 percent, and the chance of profit is 45 percent, the total probability of the outcomes worth more than $18.00.

## Questions and answers

### Why must all ten inputs have the same rarity?

A trade-up contract takes inputs of one rarity and produces outputs one rarity higher. The calculator rejects any mix before it works out the odds.

### Does the calculator include Steam fees?

Only if the Steam fee switch is on. Each outcome price then has the exact Steam fee applied.

### Why are Covert inputs rejected?

The rule for Covert inputs is still being verified, so the calculator does not calculate them yet.
