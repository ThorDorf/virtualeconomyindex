---
title: "Is opening CS2 cases worth it? Expected value of every case"
working-title: "Is opening Counter-Strike 2 cases worth it? The expected value of every case"
slug: "is-opening-cs2-cases-worth-it-expected-value-of-every-case"
description: "Is opening CS2 cases worth it? See the expected value of every case, why most openings return less than the cost and the chance of profit."
type: article
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
takeaways:
  - "Expected value is a long-run average: for most cases it is below the cost of the case plus the key, so most openings return less than the cost."
  - "A few rare, expensive items pull the average up, but they are so unlikely that most openings produce items worth far less than the price paid."
  - "Expected value changes with every price update, so read it with its date and never as a forecast."
related-tools:
  - case-expected-value
related-items: []
related-terms:
  - expected-value
  - return-on-investment
  - drop-rate
sources:
  - title: "Counter-Strike 2 published case odds (Valve, in-game case contents screen)"
    url: "https://www.counter-strike.net/"
  - title: "Virtual Economy Index: case expected value and return methodology"
    url: "https://virtualeconomyindex.com/methodology/case-expected-value/"
  - title: "Virtual Economy Index: reference price methodology"
    url: "https://virtualeconomyindex.com/methodology/reference-price/"
disclosure: none
---

For most Counter-Strike 2 cases, opening one is not worth it in money terms: the average value of the item you receive is lower than what the case and the key cost. Expected value is a long-run average, and most openings return less than the cost. The table below shows every case at current prices.

## What is the expected value of a case?

The [expected value](/glossary/expected-value/) of a case is the average reference price of the item one opening gives, weighted by the chance of each outcome. Valve publishes the chance of each rarity tier, and the site's own [drop rate](/glossary/drop-rate/) settings follow those published odds. Within a tier, every item is equally likely.

The calculation has four steps:

1. Take each rarity tier and its published chance.
2. Find the average value of the items in that tier, using reference prices.
3. Weight each item by the chance of each wear grade and, where the case offers it, of StatTrak.
4. Add the tiers together.

The cost is the case price plus the key price, which is currently {{key-price}}. The [return on investment](/glossary/return-on-investment/) is the expected value minus the cost, divided by the cost. The full formula, every input and every edge case are on the [case expected value methodology page](/methodology/case-expected-value/).

Expected value is a long-run average and most openings return less than the cost. It describes what many openings average out to, not what your next opening will give.

## Which cases return the most and the least today?

The table lists every case with its expected value and its return on investment, sorted by return, at the time shown.

{{table:case-returns}}

The table above shows the expected value and return of every case as of {{as-of}}.

You can also look at each case on its own page in the [list of cases](/cs2/cases/), with its price, contents and price history. A case without enough priced items shows no expected value, rather than a guess.

The ranking moves. A case near the top today can fall when one of its expensive items drops in price, and the reverse is also true.

## Why do most openings return less than the cost?

Two things work together.

**The prize is concentrated in very rare outcomes.** Most of a case's expected value comes from the top tiers, which are the least likely. The lowest tier is by far the most likely and holds items worth a small fraction of the cost. A single rare item can be worth many times the cost, and the average counts it, but you will not meet it in most openings.

**The cost includes a key.** A case alone is cheap. The key is a fixed price every time, and today it is {{key-price}} as of {{as-of}}. The key therefore forms a large part of the cost of cheap cases, and it must be recovered by the item before an opening breaks even.

The case price itself is also a market price. The price history of the whole group of cases is shown in the chart of the [VEI CS2 Case Index](/indexes/cs2-case-index/).

{{chart:index:cs2-case-index:90-days}}

The chart above shows the VEI CS2 Case Index over the last 90 days as of {{as-of}}.

Moves in the index change the cost side of the calculation, while moves in item prices change the value side. The two do not always move together, which is why the table above needs a date.

## What is the chance of profit?

The chance of profit is the total probability of outcomes whose price is above the cost. It is a different number from expected value, and it is usually much lower than people expect.

Because the average is pulled up by rare items, the typical opening is worth less than the average. When the average is close to the cost, most openings are still below it: only the rare high outcomes lift the mean. Our [case expected value calculator](/cs2/tools/case-expected-value/) shows the chance of profit for each case next to its expected value and return on investment, so you can see both numbers for the same date.

Here is an illustration, not a live figure. Suppose a case with a key costs 3.39 dollars, and 95 openings in 100 give an item worth under that amount. The average can still reach 3.39 dollars if the remaining 5 openings give items worth a much larger amount. A buyer who opens ten cases then has a good chance of finishing with less than they spent, even though the average says the case is close to break-even.

## What does this page not tell you?

It does not tell you what to do. This article describes how the numbers are made and what they show on the date given. It is information, not financial advice.

It also leaves things out:

- **Selling costs.** The expected value uses reference prices. Selling an item costs a fee, and on the Steam Community Market the proceeds stay in the Steam Wallet. The expected value does not subtract these.
- **Wear and rare variants.** The exterior probabilities are our model, not a published figure. Rare patterns and special floats that sell above the normal price are not modelled.
- **Missing prices.** A variant without a current price uses its last daily close if that is recent, and is otherwise excluded. The methodology page lists these rules.
- **The future.** Prices change. A past or present expected value says nothing about the next one.

The reviewer of this page checks every figure shown against the site's data and every external fact against its source before publication.

## Sources

- Valve, published odds of Counter-Strike 2 cases: the chance of each rarity tier. Primary source for the tier odds used here.
- Virtual Economy Index, case expected value and return methodology: formula, inputs, edge cases and worked example.
- Virtual Economy Index, reference price methodology: how each price in the calculation is formed.
- The data short codes on this page are filled from the site's own database and carry the time of the data.
