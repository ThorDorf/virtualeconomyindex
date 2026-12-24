---
title: "Float value"  # equals the term, as content/glossary task CNT-025 step 2 fixes it; shorter than the 30 characters of content/README.md section 2 (see the completion note)
working-title: ""
slug: "float-value"
description: "A float value is a number from 0.00 to 1.00 that shows how worn a Counter-Strike 2 skin is and sets its exterior. Within an exterior it can move a price."  # 120 to 155 characters
type: glossary
status: published
game: cs2
reviewer: ""  # filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
term: "Float value"
short-definition: "A float value is a number between 0.00 and 1.00 that shows how worn a Counter-Strike 2 skin is and sets its exterior."  # at most 50 words
related-tools:
  - float-ranges
related-items:
  - "ak-47-redline"
related-terms:
  - wear
  - factory-new
  - minimal-wear
  - field-tested
  - well-worn
  - battle-scarred
---

A float value is a number between 0.00 and 1.00 that shows how worn a Counter-Strike 2 skin is and sets its exterior.

## Explanation

{{figure:wear-scale}}

The game gives every skin a float value when the skin is made. A value near 0.00 means a skin with almost no wear, and a value near 1.00 means a heavily worn one. The float value decides which of the five exteriors the skin belongs to. The bands are fixed. Factory New covers float values from 0.00 up to but not including 0.07. Minimal Wear covers 0.07 up to but not including 0.15. Field-Tested covers 0.15 up to but not including 0.38. Well-Worn covers 0.38 up to but not including 0.45. Battle-Scarred covers 0.45 up to and including 1.00.

Two skins in the same exterior can still have different float values. Some buyers pay more for a lower value within an exterior, so the exact number can change a price even when the exterior is the same. The site shows a calculated float with four decimal places, such as 0.0960, and shows the bounds of a band with two decimal places, such as 0.07.

## Example

A skin with a float value of 0.0699 is Factory New, while one with 0.0700 is Minimal Wear, because 0.07 is the first value of the Minimal Wear band. The reference price of the default variant of AK-47 | Redline is {{price:ak-47-redline}}, as of {{as-of}}.

## Related terms

- [Wear (exterior)](/glossary/wear/)
- [Factory New](/glossary/factory-new/)
- [Minimal Wear](/glossary/minimal-wear/)
- [Field-Tested](/glossary/field-tested/)
- [Well-Worn](/glossary/well-worn/)
- [Battle-Scarred](/glossary/battle-scarred/)

See it on the site: the [float range lookup](/cs2/tools/float-ranges/) shows which exteriors exist for a range of float values and the exterior of a float value you enter.
