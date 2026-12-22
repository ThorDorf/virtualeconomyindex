---
title: "Data freshness: methodology"  # H1 of the page, 30 to 60 characters
working-title: ""  # optional: full title of specification section 9.3 when title is shortened
slug: "data-freshness"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "When a Counter-Strike 2 marketplace price counts as current, stale or expired, what each state shows on a page, and what a page does with no current price."  # 120 to 155 characters
type: methodology  # content type of this template
status: published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-22  # YYYY-MM-DD, changes only on a material change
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

Data freshness is the rule that decides how old a marketplace price may be before the site counts it as current, greys it out, or stops showing it.

## Formula

Each marketplace price has a "last confirmed" time. The age of that time is compared with two limits, 6 hours and 72 hours, which gives three states:

| State | Rule | Behaviour |
|---|---|---|
| Current | Confirmed within 6 hours | Shown normally; counts toward metrics and gates |
| Stale | Confirmed 6 to 72 hours ago | Row greyed with a "stale" label; excluded from every derived metric |
| Expired | Older than 72 hours | Row not shown |

Albion Online has no public price list. Players report what they see, so there the age is counted from the moment a player saw the price, and a price is current for about a day. The page always shows that time.

The limits live in configuration and can change. Every change is listed in the change log.

## Inputs and sources

- **Last confirmed:** the time of the last successful poll that saw the price. It is not the time of the last change. The site stores only changes to a price, so a price that stays the same for days remains current for as long as each poll confirms it.
- **Observation time:** every number on a page carries its source marketplace and the time it was observed. A page shows that time as {{as-of}}, in Coordinated Universal Time.
- **Current time:** the age of each price is measured against the current time in Coordinated Universal Time, so every visitor sees the same states for the same moment.

## Edge cases

- **No current price:** when a page has no current price, its headline shows the last daily close, labelled with the words "Last known price" and the date of that close. Change badges show "—". The primary call to action becomes "Set an alert", or "View price history" before the alerts feature exists. Product structured data is left out of the page.
- **Long absence:** after 14 consecutive days without a current price, the page falls to the NoIndex state, which keeps it online but out of search results and sitemaps.
- **The page is never removed:** a page is not deleted when its item disappears or its prices expire. It keeps its last known price and its history (URL-5).
- **Some marketplaces current, some stale:** only the current rows count toward the reference price. A stale row is greyed out and excluded, and it does not appear in the eligibility count of any movers list or index.
- **Price confirmed again:** when a stale or expired price is confirmed by a new successful poll, its last confirmed time is renewed and its state returns to current.

## Worked example

Illustrative example: one marketplace price was last confirmed 5 hours ago, so it is Current and counts toward the reference price. A second was confirmed 20 hours ago, so it is Stale, greyed out and excluded. A third was confirmed 4 days ago, so it is Expired and is not shown. The durations are round and chosen for illustration.

## Change log

Thresholds can change; every change is listed in the change log.

- 18 Dec 2026: First publication.

## Related metrics

- [Reference price](/methodology/reference-price/): the value that uses only current prices.
- [Lowest ask](/methodology/lowest-ask/): the price that each marketplace row shows, with its last confirmed time.
- [Liquidity score](/methodology/liquidity-score/): a score that depends on how many marketplaces are current.
