# Content style guide

This folder holds every hand-written text of virtualeconomyindex.com as Markdown files with YAML front matter. Specification: `docs/02-product-specification.md` sections 2 and 9, `docs/03-search-engine-optimisation-playbook.md` sections 3.1 and 7, `docs/08-data-sources-and-compliance.md` sections 5 and 9, `docs/05-monetisation-plan.md` section 5.3. `docs/01-decisions.md` wins over everything here.

To write a page, copy the template for its type from `content/_templates/`, remove the `.template` ending, save it under the folder for its type and follow the rules below.

## 1. Folders

Every file is `content/<folder>/<slug>.md`. The slug is the file name without `.md` and equals the `slug` field of the front matter.

| Folder | Front matter `type` | URL |
|---|---|---|
| `articles/` | `article`, `guide` | `/learn/{slug}/` |
| `glossary/` | `glossary` | `/glossary/{slug}/` |
| `methodology/` | `methodology` | `/methodology/{slug}/` |
| `marketplaces/` | `marketplace` | `/marketplaces/{slug}/` |
| `updates/` | `update` | `/cs2/updates/{slug}/` |
| `statistics/` | `statistics` | `/statistics/{slug}/` |
| `tools/` | `tool` | text for `/cs2/tools/{slug}/` |
| `authors/` | `author` | `/authors/{slug}/` |
| `legal/` | `legal` | `/legal/{slug}/` |
| `pages/` | `page` | `about.md` and `contact.md` only |
| `press/` | owned by workstream GRO, not by CNT | |

Working-material rule: any file or folder whose name starts with an underscore, any `README.md`, and any file not ending in `.md` is never imported or published. This file and `content/_templates/` are therefore never published.

## 2. Front matter

Every file starts with a YAML block between two lines of three hyphens. Field names are lower case with hyphens. Dates are `YYYY-MM-DD`.

| Field | Applies to | Rule |
|---|---|---|
| `title` | all | 30 to 60 characters; also the H1 of the page. |
| `working-title` | optional, any | The full title from specification section 9.3 when `title` is a shortened form of it. |
| `slug` | all | Lowercase, hyphenated; never changes after publication (URL-5). |
| `description` | all | 120 to 155 characters, one or two full sentences, no figure that changes daily. |
| `type` | all | `article`, `guide`, `glossary`, `methodology`, `marketplace`, `update`, `statistics`, `tool`, and also `legal`, `page`, `author` (for `legal/`, `pages/` and `authors/`; they match the `content_pages.content_type` values `Legal` and `Author`). |
| `status` | all | `draft` or `published`. |
| `game` | all | The slug of a game (`cs2`, `osrs`, `rs3`, `poe`, `poe2`, `mtg`, `ffxiv`, `eve`, `albion`, `rust`, `dota2`, `tf2`, `gw2`, `warframe`, `hypixel-skyblock`, `pokemon`, `yu-gi-oh`) or `all`. |
| `author` | all except glossary (optional there) | Slug of a file in `authors/`. Machine-drafted text uses `author: editorial-team` and `machine-assisted: true`. |
| `reviewer` | all | Slug of a file in `authors/`; differs from `author` when the text was drafted by a machine. |
| `reviewed` | all | Date of the review pass. Required before `status: published` (playbook 03 section 7.6 item 1); empty while `draft`. |
| `published`, `updated` | all | Dates; `updated` changes only on a material change. |
| `takeaways` | article, guide, update | Exactly 3 strings. Not printed on the page. |
| `related-tools`, `related-items`, `related-terms` | optional | Lists of slugs; the build fails on an unknown slug. |
| `sources` | article, guide, update, statistics | List of entries with `title` and `url`; at least 2. |
| `disclosure` | marketplace, any text with affiliate links | `affiliate` or `none`. |
| `machine-assisted` | all | `true` or `false`. |
| `term`, `short-definition` | glossary | The term as displayed; definition of at most 50 words. |
| `marketplace` | marketplace | Slug matching the database. |
| `metric`, `changelog` | methodology | Metric key; list of entries with `date` and `change`. |

## 3. Writing rules

Length and structure:

| Type | Length | Structure |
|---|---|---|
| Article and guide | 200 to 450 words | Show, do not tell (owner, 2026-12-23). The answer in the first paragraph, then item tiles, a graph or a table before the next paragraph. H2 sections phrased as questions where natural. A comparison is a table, steps are a numbered list, no paragraph is longer than about three sentences. Takeaways and sources in the front matter. This replaces the 800 to 3,000 words of the older specification documents. |
| Glossary term | 150 to 350 words | Definition, explanation, example, related terms. |
| Methodology | 300 to 800 words | Definition in one sentence, formula, inputs and sources, edge cases, worked example, change log, related metrics. |
| Marketplace profile | 400 to 800 words | What it is, fees, payment, strengths, weaknesses, who it suits; no star rating. |
| Update page | 300 to 800 words | Summary, what was added, market effect, what changed, sources. |

Rules:

1. Answer the question in the first paragraph.
2. Phrase H2 headings as questions where natural. Headings never skip a level. The body never contains an H1: the page title is the H1.
3. Plain English, short sentences, second person allowed. Write a term in full the first time it appears (TECH-14).
4. Item names are written as "AK-47 | Redline". Use the vocabulary of specification section 2.1: an item is one skin or other object, a variant is one tradable form of an item, the default variant is the one item pages show.
5. Formats (specification section 2.2), format examples only:
   - Money in United States dollars: `$0.03`, `$31.20`, `$1,234.56`; statistic tiles `$3.42M`, `$4.21B`.
   - Percent change with sign and arrow: `▲ +4.1%`, `▼ −2.3%`, `0.0%`.
   - Counts with thousands separators: `12,480`.
   - Index value with two decimals: `1,042.37`.
   - Float: two decimals for range bounds (`0.07`), four for calculated floats (`0.0960`).
   - Time in Coordinated Universal Time: "just now", "4 minutes ago", "3 hours ago", "5 days ago", then a date such as `16 Dec 2026` from 7 days.
   - Missing value: `—`.
   These are formats only. Real figures are written as short codes (section 4 of this guide).
6. No star ratings anywhere.
7. Articles about investing or price outlook end with the exact sentence "This is information, not financial advice." Describe what happened; never say an item "will" rise or fall. An author who holds an item they write about says so.
8. Corrections are dated at the foot of the page.
9. Banned words and phrases (compliance sections 5.1, 5.5, 9.1 and 9.7, decision POS-5). Never write:
   - "official" (as a description of this site, a price or a marketplace), "partner of Valve", "powered by Steam", "approved by", "partner" for a marketplace without a written agreement;
   - "guaranteed", "risk-free", "safe investment", "returns" (as a promise of profit; the metric names "return on investment" and `{{case-return:<case-slug>}}` are allowed);
   - "buy now before it rises" and any pressure wording of that kind;
   - "benchmark" for a financial product;
   - "best case sites" and any recommendation of a gambling, case-opening or skin-betting site;
   - no star rating, no "recommended" or "best marketplace" on a marketplace profile;
   - never copy a marketplace's descriptions, photographs, screenshots or reviews.
10. Affiliate links are never written by hand. A link to a marketplace is the short code `{{marketplace-link:<marketplace-slug>}}`, which the site renders through `/go/` with the label "Affiliate". A page that contains one sets `disclosure: affiliate` and places the one-sentence disclosure of monetisation plan section 5.3 above the first such link: "Links marked "Affiliate" may earn us a commission at no cost to you. Commissions never change the order of any table." followed by a link to `/legal/affiliate-disclosure/` with the text "How we make money".

## 4. Data short codes

A short code is replaced at build time with the site's own data, its source and its observation time. A sentence whose value is missing is left out of the page, so put a value in a sentence of its own. The only short code fixed by the specification is `{{price:<item-slug>}}`; the rest of this table is defined here and the renderer implements exactly this table.

Index slugs are those of specification section 3.14: `cs2-100`, `cs2-case-index`, `cs2-market-capitalisation`. An unknown slug, key or range fails the build.

Inline value codes (written inside a sentence):

| Code | Renders |
|---|---|
| `{{price:<item-slug>}}` | Reference price of the item's default variant. |
| `{{price:<item-slug>/<variant-slug>}}` | Reference price of the named variant. |
| `{{lowest-ask:<item-slug>}}` | Lowest ask across marketplaces for the default variant, with the marketplace name. |
| `{{change:<item-slug>:<24h\|7d\|30d>}}` | Percent change of the default variant over the period. |
| `{{case-price:<case-slug>}}` | Reference price of the case. |
| `{{case-expected-value:<case-slug>}}` | Expected value of one case opening at current prices. |
| `{{case-return:<case-slug>}}` | Expected value as a percent of case price. |
| `{{key-price}}` | Reference price of the case key. |
| `{{index-value:<index-slug>}}` | Last daily close of the index. |
| `{{index-change:<index-slug>:<24h\|7d\|30d\|1y>}}` | Percent change of the index over the period. |
| `{{index-base-date:<index-slug>}}` | Base date of the index. |
| `{{market-capitalisation:cs2}}` | Total market capitalisation of CS2 items. |
| `{{fee:<marketplace-slug>:<seller\|buyer\|deposit\|withdrawal>}}` | The configured fee of that kind for the marketplace: a short text when the fee varies, "not confirmed" when it is unknown. |
| `{{fee-checked:<marketplace-slug>}}` | Date the marketplace's fees were last checked. |
| `{{count:<marketplaces\|items\|games\|variants\|cases\|collections>}}` | Number of tracked objects of that kind. |
| `{{statistic:<figure-key>}}` | A named figure of a statistics page. |
| `{{first-observation-date}}` | First day with a daily close of our own, never a calculated day. |
| `{{stattrak:<typical-premium\|cheaper-share\|compared>}}` | What StatTrak typically adds in percent, the share of items that are cheaper with it, or the number of prices compared. |
| `{{training:<price-list>:<cost\|method>:<lowest\|highest>}}` | The cheapest or most expensive training method of a price list, or what the highest level costs with it. |
| `{{as-of}}` | Observation time of the data on the page, in Coordinated Universal Time. |
| `{{marketplace-link:<marketplace-slug>}}` | Link to the marketplace through `/go/` with the label "Affiliate" where one applies. |

Prices in a text about a game with its own currency are printed in that currency; the `game` of the front matter decides.

A new article is linked from the pages it is about through `RelatedArticles:Pages` in `site/src/VirtualEconomyIndex.Web/Configuration/Web.RelatedArticles.json`.

Block codes (each alone on a line):

| Code | Renders |
|---|---|
| `{{chart:item:<item-slug>:<range>}}` | Price chart of an item. |
| `{{chart:case:<case-slug>:<range>}}` | Price chart of a case. |
| `{{chart:index:<index-slug>:<range>}}` | Chart of an index. |
| `{{chart:market-capitalisation:cs2:<range>}}` | Chart of CS2 market capitalisation. |

`<range>` is `30-days`, `90-days`, `1-year` or `all`.

`{{figure:<name>}}` draws an explanation in place of a paragraph; the names are these and no others:

| Code | Draws |
|---|---|
| `{{figure:wear-scale}}` | The five wears on the float scale from 0 to 1. |
| `{{figure:float-range}}` | The wears of an example skin whose float value runs from 0.10 to 0.70. |
| `{{figure:seller-fees}}` | What the seller pays on a sale of 100 dollars, for every marketplace whose fee is confirmed. The only figure with live data. |
| `{{figure:steam-fee}}` | How 10 dollars on the Steam Market are divided. |
| `{{figure:reference-price}}` | How the median of the offers is found. |
| `{{figure:spread}}` | The gap between the highest bid and the lowest ask. |
| `{{figure:data-freshness}}` | How old a price may be. |
| `{{figure:trade-up}}` | Ten skins in, one skin out. |
| `{{figure:case-odds}}` | The official chances of a case. |

`{{items:<key>}}` shows items as large tiles with picture, price and graph. Prefer it to a table for up to 12 items:

| Code | Renders |
|---|---|
| `{{items:most-expensive:<category-path\|all>:<count>}}` | The most expensive items of a category. |
| `{{items:cheapest:<category-path\|all>:<count>}}` | The cheapest items of a category. |
| `{{items:most-expensive-named:<name-part>:<count>}}` | The most expensive items with this in their name. |
| `{{items:pick:<item-slug>:<item-slug>…}}` | The named items, in this order. `<item-slug>/<variant-slug>` picks a variant. |

Articles told in pictures. When one of these is the first thing in a text, it opens the page: only the title stands above it, and author and dates go below the text. Copy `is-opening-cs2-cases-worth-it-expected-value-of-every-case.md`.

| Code | Renders |
|---|---|
| `{{pair:<item-slug>:<item-slug>}}` | Two items against each other on their own colours, with picture and price. `<item-slug>/<variant-slug>` picks a variant, `<item-slug>@<game-slug>` an item of another game. |
| `{{board:<item-slug>:<item-slug>…}}` | Up to 12 items beside each other. |
| `{{closeup:<shadow\|stamp>:<item-slug>:<item-slug>}}` | The same place on two trading cards, large, with their prices. With one card only the picture is shown. |
| `{{training-pair:<way>:<way>}}` | What two ways to train a skill cost. A way is `<list>/<method>/<item-slug>`, with `/<level>` for less than the highest level, or a list by itself for its cheapest way. |
| `{{training-figure:<cost\|units\|hours>:<way>}}` | One number about a way, in a sentence. Hours need `UnitsPerHour` of the method in `Web.ItemPriceLists.json`. |
| `{{alchemy:best}}`, `{{alchemy:item:<item-slug>}}`, `{{alchemy:board:<count>}}` | High Level Alchemy: the best item of today, or any item, against the coins the spell pays; the best items with the profit of a cast. |
| `{{alchemy-figure:<profit\|hour>}}` | What the best item earns with a cast or an hour, in a sentence. |
| `{{sale:offers:<item-slug>}}`, `{{sale:keep:<marketplace-slug>:<marketplace-slug>:<item-slug>}}` | One item at the cheapest and the dearest marketplace; what is left of its price after the seller fee of two marketplaces. |
| `{{then-now:<days>:<item-slug>}}` | What an item cost on its first day with a price among the last so many days, against now. |
| `{{times:<item-slug>:<item-slug>}}` | In a sentence: how many of the second item the first one buys. |
| `{{show:<item-slug>}}` | One item, as large as the screen. |
| `{{case-story:knife:<case-slug>}}` | What a knife costs from the case, and what the middle knife of the case costs to buy. |
| `{{case-story:key:<case-slug>}}` | The case against its key. |
| `{{case-story:wall:<case-slug>:<count>}}` | Everything that many openings typically give, as pictures. |
| `{{case-story:board:<count>}}` | The cases that give back most of each dollar. |
| `{{case-story:instead:<case-slug>:<count>:<item>:<item>…}}` | The first of the items that the money of that many openings buys. |
| `{{case-opening:<case-slug>:<figure>}}` | In a sentence: `cost`, `key-cents`, `knife-openings`, `knife-cost`, `knife-refund`, `knife-net`, `knife-price`; with `:<count>` behind it `cost`, `typical-value` and `without-red`. |

`{{table:<key>}}` renders a table; the keys are these and no others:

| Code | Renders |
|---|---|
| `{{table:marketplace-fees}}` | Fees of every marketplace. |
| `{{table:marketplace-price-levels}}` | Average price level of each marketplace against the reference price. |
| `{{table:case-returns}}` | Expected value and return of every case. |
| `{{table:case-prices:<active\|discontinued\|all>}}` | Case prices, filtered by drop-pool status. |
| `{{table:cheapest:<category-path\|all>:<count>}}` | The items of a category with the lowest reference price, each once, with the lowest price and where it is asked. |
| `{{table:cheapest-under:<weapon-slug>:<maximum-dollars>:<count>}}` | The cheapest items of a weapon under a maximum price in dollars. |
| `{{table:most-expensive:<category-path\|all>:<count>}}` | The items of a category with the highest reference price, each once. |
| `{{table:most-expensive-named:<name-part>:<count>}}` | The items with this in their name, such as `Charizard`, the highest reference price first. Spaces are allowed. |
| `{{table:index-constituents:<index-slug>:<count>}}` | The largest constituents of an index. |
| `{{table:movers:<gainers\|losers>:<24h\|7d\|30d>:<count>}}` | Biggest gainers or losers over the period. |
| `{{table:variant-prices:<item-slug>}}` | Prices of every variant of an item. |
| `{{table:marketplace-comparison:<item-slug>}}` | Prices of an item on each marketplace, ordered by total buyer price. |
| `{{table:premium:<stattrak\|stattrak-cheaper>:<count>}}` | The items StatTrak makes most expensive in percent, or the most expensive items that cost less with it. |
| `{{table:stattrak-premium-by-price}}` | What StatTrak typically adds, by price of the item. |
| `{{table:training-costs:<price-list>:<count>}}` | What the highest level of a skill costs with each method of its price list, such as `prayer-training`. |
| `{{table:skill-costs}}` | The cheapest way to the highest level of every skill with a price list. |
| `{{table:high-alchemy:<count>}}` | The items High Level Alchemy earns the most with until the buy limit starts again. |
| `{{table:spread-and-liquidity:<count>}}` | Items with their spread and liquidity score. |
| `{{table:capitalisation-by-category}}` | Market capitalisation split by category. |
| `{{table:rarity-prices}}` | Typical prices by rarity grade. |
| `{{table:since-update:<update-slug>:<count>}}` | Top movers since an update. |

`{{figure:<key>}}` shows a drawn explanation that is the same every day, except `seller-fees`, which draws the fees from the configuration. Prefer it to a paragraph or a table that says the same:

| Code | Renders |
|---|---|
| `{{figure:wear-scale}}` | The five exteriors on the scale from 0 to 1. |
| `{{figure:float-range}}` | An example skin with floats from 0.10 to 0.70 only. |
| `{{figure:case-odds}}` | The official chance of each rarity grade. |
| `{{figure:trade-up}}` | Ten skins from two collections and the chance of each collection. |
| `{{figure:steam-fee}}` | Where 10 dollars go on the Steam Market. |
| `{{figure:seller-fees}}` | What each marketplace takes from the seller on 100 dollars. |
| `{{figure:reference-price}}` | How the middle price is found. |
| `{{figure:spread}}` | The gap between the best offer and the best bid, in dollars. |
| `{{figure:data-freshness}}` | How old a price may be. |

## 5. Links

- Internal links are root-relative paths with a trailing slash, for example `/cs2/cases/`.
- An article has 3 to 8 links in the text to data pages (item, list, case, index, marketplace, statistics) and a link to the tool that does the calculation, where there is one. Item tiles count as links.
- `related-items` starts with the item that fits the title best: its picture opens the page.
- Anchor text describes the target. Never "click here" or "read more".
- External links appear only in `sources` or point to primary sources.
- Never link to a gambling, case-opening or skin-betting site (POS-5).

## 6. Review and publication

- Drafts are written with `status: draft`.
- A separate senior review pass (task CNT-066) checks every figure against the site's data, fills `reviewer` and `reviewed` and sets `status: published`. Legal and company pages are published by CNT-009 after the legal review.
- A page without `reviewer` and `reviewed` does not build when its status is `published`.
- At most 6 articles are published per month.

## 7. Checklist before opening a pull request

- [ ] 1. Front matter complete for the type, every field of section 2 that applies.
- [ ] 2. Title 30 to 60 characters, description 120 to 155 characters, length within the table of section 3.
- [ ] 3. The first paragraph answers the question.
- [ ] 4. Short codes instead of every price, change, index value, fee and count.
- [ ] 5. Link counts as in section 5.
- [ ] 6. No banned word of section 3 rule 9.
- [ ] 7. `sources` present where the type requires them, at least 2 entries.
- [ ] 8. `disclosure` set correctly; disclosure sentence above the first affiliate link.
- [ ] 9. No H1 in the body and no skipped heading level.
- [ ] 10. Every slug in `related-*` and every short code slug exists.
- [ ] 11. `takeaways` has exactly 3 strings where the type requires them.
- [ ] 12. `status: draft`, `reviewer` and `reviewed` left for the review pass.
