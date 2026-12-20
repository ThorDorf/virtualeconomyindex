---
title: "Trade-up contract"  # H1 of the page, 30 to 60 characters
slug: "trade-up-contract"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "A trade-up contract trades ten skins of one rarity grade for skins of the next grade. Learn how its odds and expected value are calculated."  # 120 to 155 characters
type: glossary
status: published
game: cs2
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
term: "Trade-up contract"
short-definition: "A trade-up contract exchanges ten skins of one rarity grade for one skin of the next grade, drawn from the collections of the inputs."
related-tools:
  - "trade-up-calculator"
related-terms:
  - "collection"
  - "rarity-grade"
  - "float-value"
  - "expected-value"
  - "return-on-investment"
---

A trade-up contract exchanges ten skins of one rarity grade for one skin of the next grade, drawn from the collections of the inputs.

## Explanation

A trade-up contract in Counter-Strike 2 needs ten inputs. All ten must have the same rarity grade, all must be StatTrak or all must be normal, and none may be a Souvenir. The inputs must also sit below Covert, because the site's calculator does not model contracts that start from Covert skins. The output is one skin one rarity grade above the inputs, and it can come only from the collections that the inputs belong to.

The chance of each outcome depends on how many inputs each collection supplies. For a collection with a given number of inputs, each output skin from that collection has a chance equal to the input share of that collection, divided by the number of output skins the collection offers at the next grade. The output float follows from the average float of the ten inputs, placed within the range of the output skin.

The contract has a cost, the total of the ten input prices. Its expected value is the sum over all outcomes of each outcome's chance multiplied by that outcome's reference price. The return on investment compares the expected value with the cost.
## Example

Seven inputs from collection A, which has two outcome skins, and three inputs from collection B, which has three outcome skins, give each collection A outcome a 35 percent chance and each collection B outcome a 10 percent chance. The chances add up to 100 percent, because two outcomes at 35 percent and three at 10 percent make 100 percent. The expected value then follows from the reference price of each outcome, and the calculator shows it next to the cost of the ten inputs.

## Related terms

- [Collection](/glossary/collection/)
- [Rarity grade](/glossary/rarity-grade/)
- [Float value](/glossary/float-value/)
- [Expected value](/glossary/expected-value/)
- [Return on investment](/glossary/return-on-investment/)

See it on the site: [Trade-up contract calculator](/cs2/tools/trade-up-calculator/) and [collections](/cs2/collections/).
