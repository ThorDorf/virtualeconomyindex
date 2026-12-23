---
title: "CS2 case odds: the official drop rates explained"  # H1 of the page; 48 characters
working-title: "Counter-Strike 2 case odds: the official drop rates explained"  # entry 3 of specification section 9.3
slug: "cs2-case-odds-the-official-drop-rates-explained"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "Valve's published CS2 case odds give each rarity tier a fixed chance per opening. See the five tier odds, how StatTrak and wear work, and what they mean."  # 120 to 155 characters
type: article  # content type of this template
status: published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # filled by the review pass
reviewed: ""  # filled by the review pass
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-23  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text
takeaways:  # exactly 3 strings
  - "Valve publishes one chance per rarity tier for each case opening, and the chance of the rarest tier, a rare special item, is a fraction of one percent."
  - "The published odds cover the rarity tier only. The wear of a drop is not published, so the site models it and says so."
  - "Odds describe one opening. Weighted by current prices, they tell you the average value of a case, which is a long-run figure and not a prediction for your next opening."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - case-expected-value
related-items: [kilowatt-case, recoil-case, operation-phoenix-weapon-case]
related-terms:  # optional list of glossary slugs, unknown slug fails the build
  - drop-rate
  - rare-special-item
  - rarity-grade
sources:  # at least 2 entries, primary sources first
  - title: "Counter-Strike probability disclosure, csgo.com.cn, 11 September 2017"  # primary source: the publisher's China-region news site
    url: "https://www.csgo.com.cn/news/gamebroad/20170911/206155.shtml"
  - title: "Counter-Strike 2 on Steam"  # primary source: the game's store page
    url: "https://store.steampowered.com/app/730/CounterStrike_2/"
  - title: "Dot Esports: CS:GO cases, wear and grade odds (secondary source that cites the disclosure)"  # secondary source
    url: "https://dotesports.com/counter-strike/news/csgo-cases-wear-and-grade-odds"
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

A Counter-Strike 2 case gives a knife or gloves in 0.26 percent of openings, about one in 385. The other chances are fixed too, and they do not change with how many cases you have opened.

| Rarity grade | Chance | About one in |
|---|---|---|
| Mil-Spec | 79.92 percent | 1.25 |
| Restricted | 15.98 percent | 6 |
| Classified | 3.20 percent | 31 |
| Covert | 0.64 percent | 156 |
| [Rare special item](/glossary/rare-special-item/) | 0.26 percent | 385 |

These are the official odds, announced on 11 September 2017 by the operators of the game in China. Tables on other sites are often counts of real openings, which can differ by chance.

## What is the chance of one certain skin?

Divide the chance of its [grade](/glossary/rarity-grade/) by the number of skins in that grade. If a case has two Covert skins, each has 0.32 percent, about one in 312.

{{items:pick:kilowatt-case:recoil-case:operation-phoenix-weapon-case}}

Everything inside a case is on its own page, from the [list of cases](/cs2/cases/).

## How often is it StatTrak?

One time in ten, where a [StatTrak](/glossary/stattrak/) version exists. The announcement gives a ratio of 1 to 10 that can be read in more than one way, so the 10 percent we use is our reading of it.

## Which exterior do you get?

Valve has not published that. This is our model, before the limits of each skin are applied:

| Exterior | Share |
|---|---|
| Factory New | 3 percent |
| Minimal Wear | 24 percent |
| Field-Tested | 33 percent |
| Well-Worn | 24 percent |
| Battle-Scarred | 16 percent |

Many skins cannot reach every exterior. The [float range tool](/cs2/tools/float-ranges/) shows which ones exist.

## What are the odds worth in money?

{{table:case-returns}}

This is the average value of an opening against the price of case and key, {{key-price}}. One rare knife carries much of the average, so most openings give less. Try your own number of cases in the [case calculator](/cs2/tools/case-expected-value/), or read [whether opening cases is worth it](/learn/is-opening-cs2-cases-worth-it-expected-value-of-every-case/) and [how we calculate it](/methodology/case-expected-value/).

This is information, not financial advice.
