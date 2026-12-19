---
title: "How trade-up contracts work in Counter-Strike 2"  # H1 of the page; 47 characters
working-title: ""  # the title equals entry 5 of specification section 9.3, so no longer form exists
slug: "how-trade-up-contracts-work-in-counter-strike-2"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "A trade-up contract swaps ten skins of one rarity for one skin of the next rarity up. Learn the rules, the odds and how the result's float is set."  # 120 to 155 characters
type: guide  # content type of this template
status: draft  # draft until the review pass (CNT-066) sets published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # filled by the review pass
reviewed: ""  # filled by the review pass
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-18  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text
takeaways:  # exactly 3 strings
  - "A trade-up contract exchanges ten skins of one rarity grade for one skin of the next grade, and the result can only come from the collections of the skins you put in."
  - "Each collection's chance is its share of the ten inputs, split equally between that collection's skins at the next grade, so you can work out every outcome before you commit."
  - "Check the odds, the output float and the price of every outcome first: the contract cannot be undone, and the result may be worth less than the inputs."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - float-ranges
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - trade-up-contract
  - float-value
  - rarity-grade
sources:  # at least 2 entries, primary sources first
  - title: "Counter-Strike 2 update notes of October 2025 (Valve, Steam News)"  # primary source: Valve's own release notes
    url: "https://store.steampowered.com/news/app/730/view/516350567072662004"
  - title: "Counter-Strike 2 on Steam"  # primary source: the game's store page
    url: "https://store.steampowered.com/app/730/CounterStrike_2/"
  - title: "Counter-Strike 2 update notes (Valve)"  # primary source: Valve's update archive
    url: "https://www.counter-strike.net/news/updates"
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

A trade-up contract in Counter-Strike 2 exchanges ten skins of one rarity grade for one skin of the next grade up. You choose the ten inputs, the game picks the result at random from the collections those inputs belong to, and each collection's chance equals its share of the ten inputs.

## In this guide

1. [What is a trade-up contract?](#what-is-a-trade-up-contract)
2. [Which items can you use?](#which-items-can-you-use)
3. [How are the outcomes chosen?](#how-are-the-outcomes-chosen)
4. [How is the float of the result calculated?](#how-is-the-float-of-the-result-calculated)
5. [Step by step: checking a trade-up before you make it](#step-by-step-checking-a-trade-up-before-you-make-it)
6. [What changed in October 2025?](#what-changed-in-october-2025)
7. [What can go wrong?](#what-can-go-wrong)
8. [Sources](#sources)

## What is a trade-up contract?

A trade-up contract is a feature of the game's inventory screen. You hand over several skins, and the game gives you back one skin that is rated one step higher. The inputs are used up, so a contract is final: there is no way to reverse it after you confirm.

Every skin has a rarity grade, from Consumer Grade at the bottom to Covert near the top. The [rarity grade](/glossary/rarity-grade/) is shown by the colour of the item's name, and it is the only thing that decides which step a skin sits on. A trade-up moves up exactly one step. Ten Mil-Spec skins can become one Restricted skin, ten Restricted skins can become one Classified skin, and so on.

The result is not chosen by you. It is drawn from the skins that exist one grade above, and only from collections that were represented among your inputs. A [collection](/cs2/collections/) is a named group of skins that were released together, such as the skins that drop from one case or one map. Because of that, the mix of collections you put in is the main lever you control.

People use contracts for two main reasons. Some want a particular skin and use the contract to move toward it. Others compare the price of ten cheap inputs with the prices of the possible results, to see whether the contract looks worthwhile at current prices. Either way, the mechanics are the same, and the page on the [trade-up contract](/glossary/trade-up-contract/) in our glossary gives the short definition.

Here is the price picture across grades. It matters because the price gap between one grade and the next is what makes a contract interesting in the first place.

{{table:rarity-prices}}

The table above shows typical prices for each rarity grade, taken from the site's own data as of {{as-of}}.

## Which items can you use?

Not every skin can go into a contract. The rules our calculator applies, which follow the game's rules, are these:

- **All ten inputs share one rarity grade.** You cannot mix a Mil-Spec skin with a Restricted skin.
- **All inputs are StatTrak, or none are.** A contract never mixes StatTrak and normal skins. StatTrak inputs lead to StatTrak results.
- **No Souvenir skins.** Souvenir items cannot be used as inputs.
- **The grade must be below Covert, with one exception.** For ordinary contracts the input grade is below Covert, because there is no regular grade above Covert for the output to come from. Since October 2025 there is a separate rule that uses five Covert inputs. It is covered in its own section below.
- **The input must be eligible for the contract.** Items that the game does not allow into contracts, for example items that are not tradable or have no collection, are rejected by the game itself.

Each input also has a float value, the number from 0 to 1 that records how worn the skin is. You can read about it in the [float value](/glossary/float-value/) entry. Float does not decide whether an input is allowed, but it decides how the result looks, as the next sections show.

A check of the rules before you start saves a lot of trouble. The [trade-up calculator](/cs2/tools/trade-up-calculator/) refuses any set of ten rows that breaks these rules, and it says which rule was broken.

## How are the outcomes chosen?

The outcome is drawn by chance, and the chances follow a simple formula. For each collection that supplies inputs, count how many of the ten inputs come from it, and count how many skins that collection has one grade above. Then:

**Probability of one result skin = (inputs from its collection ÷ 10) × (1 ÷ number of skins of the next grade in that collection).**

In words: the collection is picked in proportion to its share of your inputs, and then each skin of the next grade inside that collection is equally likely.

Here is an illustrative example, not live data. Suppose seven inputs come from collection A and three from collection B. Collection A has two skins at the next grade and collection B has three.

- Each collection A skin has a chance of (7 ÷ 10) × (1 ÷ 2) = 35 percent.
- Each collection B skin has a chance of (3 ÷ 10) × (1 ÷ 3) = 10 percent.
- Two skins at 35 percent and three at 10 percent add up to 100 percent, as they must.

Now add prices. Say the two collection A skins are worth 30 and 12 dollars, and the three collection B skins are worth 40, 8 and 5 dollars. Multiply each price by its chance and add the products: 10.50 + 4.20 + 4.00 + 0.80 + 0.50 gives an expected value of 20.00 dollars. If the ten inputs cost 1.80 dollars each, they cost 18.00 dollars together, so the expected value is 2.00 dollars above the cost, or about 11.1 percent of it. Only two skins are worth more than 18.00 dollars: the 30 dollar skin from collection A at 35 percent and the 40 dollar skin from collection B at 10 percent. The chance of a result worth more than the cost is therefore 45 percent, which means the more likely outcome, at 55 percent, is a result worth less than the inputs. The point of the example is the method, so use the [trade-up calculator](/cs2/tools/trade-up-calculator/) for your own numbers.

An expected value is an average over many repeats. One contract gives one result, and that single result is often worth far less or far more than the average. Describe what the numbers show; do not read them as a promise.

The prices that go into such a calculation are reference prices. The [reference price](/methodology/reference-price/) is the median of the lowest asks across marketplaces, so it is a typical price and not a price you are sure to get when you sell.

To see how the table above and the outcomes of a contract relate, look at what a contract does to value: ten inputs go in, one skin comes out, and the gap between the sum of the inputs and the one output is the whole question.

{{table:rarity-prices}}

The table above repeats the typical price of each rarity grade as of {{as-of}}, so you can set the price gap of one step against the cost of ten inputs.

## How is the float of the result calculated?

The result is a new skin, and it gets its own float. That float is not random. It is computed from the floats of your ten inputs.

The model our calculator uses is this. Take the mean of the ten input floats. Then place that mean inside the float range of the result:

**Output float = output minimum + mean of input floats × (output maximum − output minimum).**

Every skin has a minimum and a maximum float, which is why one design can only appear in some wears. Our [float range lookup](/cs2/tools/float-ranges/) lists them. A skin whose range is 0.00 to 0.80, for example, can never be worse than 0.80, however worn the inputs are.

Continuing the illustrative example above: a mean input float of 0.12 and an output range of 0.00 to 0.80 give 0.00 + 0.12 × 0.80, which is 0.0960. That float falls in Minimal Wear, which runs from 0.07 up to but not including 0.15.

The exterior of the result follows from its float, using the standard boundaries:

- Factory New: from 0.00 up to but not including 0.07
- Minimal Wear: from 0.07 up to but not including 0.15
- Field-Tested: from 0.15 up to but not including 0.38
- Well-Worn: from 0.38 up to but not including 0.45
- Battle-Scarred: from 0.45 up to and including 1.00

Two practical points follow. First, low-float inputs lead to a low-float result, so a contract aimed at Factory New needs inputs that are very close to new. Second, the inputs and the result have different ranges, so the same mean float can land in a different wear on a different result skin. If a game update changes how input floats are combined, for example by scaling each input to its own range first, the formula above changes with it, so check Valve's current notes if you rely on it.

## Step by step: checking a trade-up before you make it

A contract cannot be undone, so check it before you confirm. This is the order we suggest:

1. **Pick ten inputs that follow the rules.** Same rarity grade, all StatTrak or all normal, no Souvenir, below Covert for an ordinary contract.
2. **Write down the collection of each input.** Count how many inputs come from each one.
3. **List the skins one grade above in each of those collections.** The [collections list](/cs2/collections/) shows what each collection contains.
4. **Work out the chance of every result.** Use the formula above, and check that all chances add up to 100 percent.
5. **Find the price of each result.** Use the reference price of the exact variant, in the exterior it is likely to have.
6. **Work out the float of the result.** Take the mean of the input floats, place it within each result's range, and see which exterior each result lands in. The [float range lookup](/cs2/tools/float-ranges/) gives the ranges.
7. **Add up the cost and the expected value.** The cost is the sum of the ten input prices. The expected value is the sum of each chance times each result price.
8. **Allow for fees.** If you plan to sell the result on a marketplace, subtract the seller fee from each result price first. Steam and other marketplaces take different cuts.
9. **Look at the spread of outcomes, not only the average.** Ask what happens in the worst case, and whether you can accept it.
10. **Decide, or walk away.** Nothing forces you to go ahead.

The [trade-up calculator](/cs2/tools/trade-up-calculator/) does steps 4 to 8 for you once you enter your ten rows.

## What changed in October 2025?

Valve's update notes of October 2025 changed the rule that Covert skins cannot be used. According to those notes, which are listed in the sources below, a contract can now take five Covert skins as input and give back one knife or one pair of gloves. For StatTrak inputs the result is a StatTrak knife. The knife or gloves are chosen from the collections of the skins that were put in.

This matters for three reasons. The input count is five and not ten. The result comes from a different pool of items than an ordinary contract. And knives and gloves had been out of reach of contracts before, so the change opened a route to items that are normally expensive.

The market reacted. Reporting at the time described large moves in knife, glove and Covert prices after the update. We do not type the size of that reaction here, because the site holds its own price history for it. The dated figures belong on the site's update coverage.

How the odds work inside this five-input contract, and how the float of a knife is set, depend on details in Valve's notes. If you use this route, read the notes themselves and check the result in the calculator before you confirm.

## What can go wrong?

A contract can end badly even when the arithmetic looked fine. These are the common ways:

- **A single result worth less than the inputs.** The expected value is an average. You only get one draw, and the most likely outcome can still be a loss.
- **Prices move while you decide.** Reference prices are a snapshot. They change, and a result's price can fall between your check and your sale.
- **Thin markets.** A skin with few listings may be hard to sell near its reference price. The reference price is a typical price, not one you can count on.
- **Fees.** Selling the result costs money. Steam's fees differ from those of other marketplaces, and the lowest ask is not what a seller receives.
- **Wrong inputs.** A wrong float, a wrong exterior or a wrong collection throws the numbers off. Check each row twice.
- **A rule change.** Valve changed the rules in October 2025. Another change can alter odds, float handling or eligible items, so a guide, including this one, can be out of date.
- **Scams.** Be wary of anyone who offers to run a contract for you, or promises a fixed result. Nobody can promise an outcome.
- **No undo.** Once confirmed, the inputs are gone.

This page describes how the mechanism works. It does not tell you what to do, and it makes no claim about what any price will do next.

## Sources

The rules of the contract and the October 2025 change come from Valve's own update notes and the game's store page. The formulas for odds and float are the ones used by the site's calculator, described in its specification. Prices on this page are the site's own reference prices, written as data embeds that show the time of the data. Read [the reference price method](/methodology/reference-price/) for how they are built.

- Counter-Strike 2 update notes of October 2025, Valve, Steam News.
- Counter-Strike 2 on Steam, Valve.
- Counter-Strike 2 update notes, Valve.
