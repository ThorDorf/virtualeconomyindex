---
title: "When a price is too old"
working-title: ""  # optional: full title of specification section 9.3 when title is shortened
slug: "data-freshness"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "How old a price may be before we grey it out or stop showing it: current for 6 hours, stale until 72 hours, and then it is no longer on the page."
type: methodology  # content type of this template
status: published
game: all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-23
machine-assisted: true  # true for machine-drafted text, otherwise false
metric: data-freshness  # metric key of the derived metric
changelog:  # list of date and change
  - date: 2026-12-22
    change: "Prices of Albion Online count for a day after a player saw them"
  - date: 2026-12-18  # YYYY-MM-DD of the change
    change: "First publication"  # what changed
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - reference-price
  - lowest-ask
  - daily-close
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

A price is only useful while it is fresh. This is how old it may be.

{{figure:data-freshness}}

## Formula

| Age | What you see |
|---|---|
| Up to 6 hours | The price, which counts everywhere |
| 6 to 72 hours | The price in grey with the label "stale", which counts nowhere |
| Over 72 hours | Nothing |

Albion Online prices are reported by players. They count for about a day after a player saw them, and the page shows that time.

## Inputs and sources

The age runs from the last time we saw the price at its source, not from its last change. A price that stays the same for days is still current if we keep seeing it.

## Edge cases

- **No current price at all.** The page shows the last daily close as "Last known price", with its date.
- **Two weeks without a price.** The page stays online, but we ask search engines to leave it out.
- **Seen again.** The price is current at once.

## Worked example

Illustrative example: three marketplaces were last seen 5 hours, 20 hours and 4 days ago. The first counts, the second is grey, and the third is gone.

## Related metrics

- [Reference price](/methodology/reference-price/)
- [Lowest ask](/methodology/lowest-ask/)
- [Data sources](/methodology/data-sources/)
