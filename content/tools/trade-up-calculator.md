---
title: "CS2 Trade Up Calculator: Knife Odds, Float and Profit"
working-title: ""
slug: "trade-up-calculator"
description: "Work out the odds, float and expected profit of a CS2 trade up: ten skins for a better one, or five reds for a knife or gloves. Free, without sign-in."
type: tool
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-19
updated: 2026-12-26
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

This calculator works out what a Counter-Strike 2 trade up is worth before you make it. Tap the skins, slide their floats, and it shows every possible result with its odds, float and price, the cost, the average value and the profit after the seller fee. No sign-in is needed.

## How it works

The inputs must meet these rules (Valve's update notes of 22 October 2025 and 22 May 2026):

- ten of the same rarity below Covert, or five Covert skins for a knife or gloves;
- all are StatTrak, or none of them is;
- Souvenir skins count as normal ones.

For each collection c, with n_c of the n inputs and m_c possible results, each of those results has the probability (n_c ÷ n) × (1 ÷ m_c). The results are the items one rarity above in the collection, or for Covert inputs the knives and gloves of its case. Valve has not published the odds; this is the rule players have worked out.

The output float is OutputMinimum + mean(input floats, each scaled within its own range) × (OutputMaximum − OutputMinimum). The output exterior then follows the rules of the [float range lookup](/cs2/tools/float-ranges/).

The expected value is the sum, over the outcomes, of each probability multiplied by its reference price. The cost is the sum of the input prices. Profit, return on investment and chance of profit follow the [case expected value calculator](/cs2/tools/case-expected-value/).

## Worked example

Illustrative example: seven inputs come from collection A, which has 2 possible outcomes, and three come from collection B, which has 3. Each A outcome has a 35 percent chance (7 ÷ 10 × 1 ÷ 2), and each B outcome a 10 percent chance (3 ÷ 10 × 1 ÷ 3).

The mean input float is 0.12. Mapped into an outcome range from 0.00 to 0.80, it gives 0.0960, which is Minimal Wear.

The outcome prices are $30, $12, $40, $8 and $5. The expected value is 0.35 × 30 + 0.35 × 12 + 0.10 × 40 + 0.10 × 8 + 0.10 × 5 = $20.00.

The ten inputs cost 10 × $1.80 = $18.00. The profit is $2.00, the return on investment is 11.1 percent, and the chance of profit is 45 percent, the total probability of the outcomes worth more than $18.00.

## Questions and answers

### Does the calculator include fees?

Yes. Choose where you sell: the Steam market with its exact fee, a marketplace with one fixed fee, or no fee.

### Can five StatTrak Covert skins give gloves?

No. Gloves do not exist as StatTrak, so the result is always a StatTrak knife.
