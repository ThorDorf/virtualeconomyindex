---
title: "CS2 case odds: the official drop rates explained"  # H1 of the page; 48 characters
working-title: "Counter-Strike 2 case odds: the official drop rates explained"  # entry 3 of specification section 9.3
slug: "cs2-case-odds-the-official-drop-rates-explained"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "Valve's published CS2 case odds give each rarity tier a fixed chance per opening. See the five tier odds, how StatTrak and wear work, and what they mean."  # 120 to 155 characters
type: article  # content type of this template
status: draft  # draft until the review pass (CNT-066) sets published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # filled by the review pass
reviewed: ""  # filled by the review pass
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-18  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text
takeaways:  # exactly 3 strings
  - "Valve publishes one chance per rarity tier for each case opening, and the chance of the rarest tier, a rare special item, is a fraction of one percent."
  - "The published odds cover the rarity tier only. The wear of a drop is not published, so the site models it and says so."
  - "Odds describe one opening. Weighted by current prices, they tell you the average value of a case, which is a long-run figure and not a prediction for your next opening."
related-tools:  # optional list of tool slugs, unknown slug fails the build
  - case-expected-value
related-items: []  # optional list of item slugs, unknown slug fails the build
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

The official odds for a Counter-Strike 2 (CS2) case are fixed chances per rarity tier: 79.92 percent for Mil-Spec, 15.98 percent for Restricted, 3.20 percent for Classified, 0.64 percent for Covert and 0.26 percent for a rare special item. Each opening is a separate draw, and the odds do not change with how many cases you have opened.

## What are the official odds?

The operators of the game's China-region site announced the chances for weapon cases that need a key on 11 September 2017, when the game was still called Counter-Strike: Global Offensive. The announcement is the primary source that this article uses, and it is listed under Sources. The figures are rounded here to two decimal places so that they add up to 100 percent.

| Rarity tier | Published chance per opening |
|---|---|
| Mil-Spec | 79.92 percent |
| Restricted | 15.98 percent |
| Classified | 3.20 percent |
| Covert | 0.64 percent |
| Rare special item | 0.26 percent |

Each tier is a [rarity grade](/glossary/rarity-grade/), and the chance of a tier is called its [drop rate](/glossary/drop-rate/). The rarest tier is the [rare special item](/glossary/rare-special-item/): in a weapon case it is a knife or a pair of gloves.

Two details are easy to miss. First, a drop rate applies to a tier, not to one skin. Items inside a tier are treated as equally likely, so the chance of one particular item is the tier's chance divided by the number of items in that tier. A case with many Mil-Spec items gives each of them a smaller share of 79.92 percent than a case with few. Second, the published odds describe how a case is built. They do not say when a particular item will drop, and a long run without a rare item does not make the next opening any more likely to give one.

The odds are Valve's own and they are the only odds this article calls official. Other sites publish tables of odds too, and some are community counts of many openings. A count is an observation of a sample, so it can differ from the published figures by chance.

## How often is a drop StatTrak?

Some items in a case can drop as a StatTrak variant, which carries a kill counter. The same announcement describes the StatTrak chance as a ratio of 1 to 10 where a StatTrak version of the item exists. The wording of a ratio can be read in more than one way, so this site uses a simple model setting of 10 percent and treats it as our own assumption, not a published figure. If Valve publishes a clearer statement, the setting changes and the change is recorded in the methodology change log.

Not every item has a StatTrak version, and some cases offer none. For those items the chance is zero and the whole drop is a normal variant. A [StatTrak](/glossary/stattrak/) variant is priced separately from the normal one, so the share of StatTrak drops matters when you weigh an opening by price.

## How is the wear of a drop decided?

Valve has not published the chances of each wear level for case drops, so this section is our model and not a published fact. A drop has a float value, and the float value sets the exterior: Factory New, Minimal Wear, Field-Tested, Well-Worn or Battle-Scarred. Our model draws a raw number and gives each band a share of the draws: Factory New 3 percent, Minimal Wear 24 percent, Field-Tested 33 percent, Well-Worn 24 percent and Battle-Scarred 16 percent, uniform inside each band.

The raw number is then mapped onto the float range of the item with `minimum + raw × (maximum − minimum)`. Many skins cannot be worn all the way down or up, so the exteriors that exist for one skin depend on its range. A skin whose range stops at 0.50 has no Battle-Scarred version at all, and the draws that would land there fall into the exteriors that do exist. You can check which exteriors a range allows with the [float range lookup](/cs2/tools/float-ranges/), and the [float value](/glossary/float-value/) entry explains the number itself.

We state this as a model because the bands above come from our own methodology, and a community count of openings can show different shares. Treat the result as an estimate of what a typical opening looks like.

## What do the odds mean for the value of a case?

Odds become a value when you attach a price to every possible outcome. The expected value of a case is the average of those prices, weighted by the chance of each outcome: the tier chance, then the chance of each exterior, then the chance of StatTrak. We then compare it with the cost of one opening, which is the case price plus the key price. The full formula, inputs and edge cases are on the [case expected value methodology](/methodology/case-expected-value/) page.

This table shows the expected value and the return on investment of every case, calculated from the reference prices the site holds.

{{table:case-returns}}

The table above lists every case with its expected value and return at the data time {{as-of}}.

Two points help you read it. First, the expected value is a long-run average over very many openings. Because the rare special item is both the most valuable outcome and one of the least likely, a small number of outcomes carries much of the average, and most single openings give an item worth less than the cost. Second, the figures move with prices. A tier mean changes when the price of one of its items changes, and the value of a case changes with it, so the table is a snapshot and not a verdict on any case. You can see how prices of the cases themselves are listed on the [cases page](/cs2/cases/).

To try different prices, such as a key price you have found elsewhere, use the [case expected value calculator](/cs2/tools/case-expected-value/). It uses the same formula and lets you enter the number of cases to see the expected result for that quantity. Its result is a long-run average, not what any one set of openings will give.

Expected value also leaves out some things. It uses the reference price, which is a median across marketplaces, and what you could receive depends on the marketplace and its fees. Items that a case drops go into your inventory, and selling them is a separate step with its own cost. None of this is advice to open or not to open a case; it is a description of how the published odds combine with current prices.

This is information, not financial advice.

## Sources

- Counter-Strike probability disclosure, csgo.com.cn, 11 September 2017: the five tier chances and the StatTrak ratio.
- Counter-Strike 2 on Steam: the game's store page.
- Dot Esports, "CS:GO cases, wear and grade odds": a secondary source that cites the disclosure and reports a community count of openings.
- Our own data: the case table above, calculated from reference prices at the time shown.
