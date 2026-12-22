---
title: "Case key"  # H1 of the page, 30 to 60 characters
slug: "case-key"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "A case key is the item some weapon cases need before they open. Learn what keys add to the cost of opening a case, and how the site counts them."  # 120 to 155 characters
type: glossary
status: published
game: cs2
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
term: "Case key"
short-definition: "A case key is an item that some weapon cases require before they can be opened."
related-tools:
  - "case-expected-value"
related-items:
  - "kilowatt-case-key"
related-terms:
  - "case"
  - "drop-pool"
  - "expected-value"
  - "return-on-investment"
  - "collection"
---

A case key is an item that some weapon cases require before they can be opened.

## Explanation

Weapon cases in Counter-Strike 2 are containers that hold skins. A case that needs a key cannot be opened without one, and each opening uses one key. Keys are traded on marketplaces like other items, so their price moves with demand and the site shows it as a reference price. Some cases need no key at all. For those, the cost of an opening is the case price alone.

A key adds a fixed cost to every opening of a case that needs one. This cost is part of the calculation of the case expected value: the case price plus the key price is the cost, and the expected value of the contents is compared with that total. A case that needs a key therefore has a lower return on investment than the same contents would have without the key, whatever the contents are worth. Read the cost line of a case before you read its contents.

## Example

The key price used by the site's case calculations is {{key-price}}. A case that needs one key therefore costs its own case price plus {{key-price}} to open, before any skin is received. The site applies this rule to every case that needs a key, and it uses zero for the key of a case that needs none.

## Related terms

- [Case](/glossary/case/)
- [Drop pool](/glossary/drop-pool/)
- [Expected value](/glossary/expected-value/)
- [Return on investment](/glossary/return-on-investment/)
- [Collection](/glossary/collection/)

See it on the site: [Case expected value calculator](/cs2/tools/case-expected-value/) and [case list](/cs2/cases/).
