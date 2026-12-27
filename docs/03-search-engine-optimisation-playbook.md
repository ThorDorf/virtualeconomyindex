# 03 - Search engine optimisation playbook

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

Date: 2026-12-16. Binding source: `docs/01-decisions.md`. Research behind this document: `docs/research/02-seo.md` and `docs/research/01-competitors.md`.

**Revision note (2026-12-16).** This document was revised after the evidence review (`docs/research/08-evidence-search.md`, `docs/research/09-evidence-demand-and-traffic-model.md`, `docs/research/10-evidence-product-and-revenue.md`; decisions EVD-1 to EVD-7). The assumption register and the validation experiments are in `docs/14-assumptions-evidence-and-validation.md`. Any figure marked "estimate" is a planning assumption, not a measurement. This playbook describes how pages are released and measured; whether and what to scale is decided by the validation gates in section 11 of the decisions file (gate A in EVD-4, gate B in EVD-5), not by this playbook alone.

How to read this document:

- A rule written with "must" is a requirement for implementing tasks. No further design decision is needed.
- **Verify** marks a number or fact that the research could not confirm on a primary source, or a practitioner heuristic. The first task that depends on it confirms it, and the number lives in configuration (TECH-13) so it can be tuned without a code change.
- **Source** names where a key number comes from. "Semrush" means a public Semrush estimate for the United States, October or November 2026; these are estimates, not measured analytics.
- "The product specification" means the document that defines each page type and its data. This playbook never redefines page content; it adds the search requirements on top.
- "CS2" is the game slug for Counter-Strike 2 (URL-1) and is used in titles because that is what people type.

---

## 1. Strategy in one page

### 1.1 Where search traffic will come from

Search is the main source of visits for a neutral data site (POS-4). Comparable neutral databases get 50 to 85 percent of their visits from search: csgodatabase.com 84.5 percent, stash.clash.gg 72.4 percent, csgoskins.gg 62.5 percent, tradeupspy.com 50.2 percent (source: Similarweb, November 2026, in `docs/research/09-evidence-demand-and-traffic-model.md` section 4.4). Total visits are therefore 1.2 to 2 times organic visits; only products with strong daily-use features reach 2.5 to 4 times. The earlier statement that comparable sites get 6 to 14 percent of visits from search and 45 to 75 percent direct was wrong for this kind of site: it came from marketplaces and from a figure weighted to the United States divided by global visits. Within search, the ranked query classes are:

| Rank | Query class | Example | Page type that serves it | Demand evidence (United States searches per month, Semrush) | Risk of an artificial intelligence answer replacing the click |
|---|---|---|---|---|---|
| 1 | Item name, with or without "price" | "butterfly knife fade" | Item page `/cs2/items/{item}/` | 2,900 for one top skin; thousands of items at 100 to 3,000 (the range is a research estimate: Verify). A site with authority score 39 ranks second, but it has about 7,300 referring domains, so it is not evidence that a new domain can do the same; young domains that rank win terms of tens to hundreds of searches. | Medium to high |
| 2 | Tools and calculators | "trade up calculator" | Tool page `/cs2/tools/{tool}/` | 6,600; "trade up calculator cs2" 2,900. The incumbent has authority score 32. | Medium |
| 3 | Named market figures | "cs2 market cap" | Index page `/indexes/{index}/` | 2,400; the incumbent has authority score 39. Pricempire and CSMarketCap both publish index and market-value figures already. | Medium |
| 4 | New releases | "{new case} skins", "{new case} price" | Release page `/cs2/updates/{slug}/`, then case and item pages | No figure. Speed beats authority here (research judgement: Verify). | Low in the first days |
| 5 | Case and collection contents and investing | "{case} contents", "{case} price" | Case and collection pages | No public figure (not obtained). Only hobby sites serve it (Verify). | Medium |
| 6 | Group queries | "ak-47 skins", "cheapest knives" | List pages `/cs2/{category}/{weapon}/` | No public figure (not obtained). | Medium |
| 7 | Marketplace facts and comparisons | "csfloat vs skinport", "{marketplace} fees" | Marketplace profile and comparison pages | No public figure. Comparison queries show an artificial intelligence overview 95.4 percent of the time (source: Seer Interactive). | Very high: built for citations and links, not clicks |
| 8 | Definitions | "what is float value" | Glossary pages | No public figure. | High: built to be cited |
| 9 | Brand | "virtual economy index", "vei cs2 100" | Home and index pages | Zero today. For incumbents the brand term is about 17 times the best generic term ("csfloat" 110,000 against "trade up calculator" 6,600). | Low to medium: overviews appeared on about 83 percent of branded keywords by late September 2026 |

Classes 1 to 4 are the traffic plan (SEO-7): the evidence supports the order (55 to 75 percent chance that item, tool and index pages keep a higher click-through rate than glossary pages at the same position) but not a low risk for any class. Classes 7 and 8 exist to earn links and citations. Class 9 is the long-term asset; it grows slowly, because the index position is not unowned (Pricempire and CSMarketCap already publish single-game indexes, POS-3) and retention features are built only as their demand tests pass (POS-4).

**Artificial intelligence overviews and click-through rates (SEO-3).** The earlier risk ratings in this table ("low" for item prices, tools, indexes and brand) rested on 2025 measurements, when overviews appeared on a small minority of commercial and transactional queries, and are stale. By the third quarter of 2026 overviews appeared on roughly 80 percent of non-branded keywords (Ahrefs: 78.3 percent in September 2026; SE Ranking: 84.16 percent of tracked non-branded queries, up from 28.66 percent in May 2025), and on 83.4 percent of "price, cost or buy" queries (Seer Interactive, April 2026). Desktop click-through at position 1 fell from 16.7 to 2.1 percent while mobile held at about 15 percent (SE Ranking); Counter-Strike 2 is a desktop game, so click-through is measured by device from the first week (section 10.2). Every traffic estimate uses the table below, taken from `docs/research/08-evidence-search.md` section 4 (non-branded queries; grade B). Positions 3 to 8 are worth about 1 to 3 percent of search volume: a 300-search item query at position 5 with an overview yields about 6 visits a month, and the 2,900-search top skin about 58.

| Position | No overview | With overview, base | With overview, conservative |
|---|---|---|---|
| 1 | 22% | 9% | 4% |
| 2 | 10% | 5% | 2.5% |
| 3 | 6% | 3.2% | 1.8% |
| 4 | 4% | 2.4% | 1.2% |
| 5 | 3% | 2.0% | 0.9% |
| 6 | 2.2% | 1.5% | 0.7% |
| 7 | 1.6% | 1.1% | 0.5% |
| 8 | 1.2% | 0.85% | 0.4% |
| 9 | 0.8% | 0.55% | 0.3% |
| 10 | 0.5% | 0.4% | 0.25% |

Thirteen head terms have no demand figure, including "cs2 skins prices", "cs2 case prices", "cs2 float checker" and "steam inventory value". Section 10.4 can buy that data once, at the optional checkpoint A (EVD-4); until then the demand score of section 2.4 stands in.

### 1.2 What is deliberately not targeted

1. Marketplace promotion codes and "{marketplace} promo code" queries.
2. Gambling, case-opening and skin-betting site terms, including reviews and "best case opening sites" (POS-5).
3. Real-money trading terms that breach a game's terms of service.
4. One indexable URL per filter, sort order, currency, time range, or item-and-marketplace pair. These are the classic scaled-content patterns.
5. One indexable URL per exterior or StatTrak variant by default (URL-2). Variants are released individually, and only when they show their own demand (section 2.4).
6. Head terms such as "cs2 skin prices" in the first nine months. They are contestable only with real links and brand search (Verify: research planning assumption).
7. The full catalogue of any second vertical before gate B. Trading cards are the largest opportunity (single product names carry 60,000 to 90,000 searches; reachable organic demand is estimated at about 90,000 visits a month, more than every other expansion vertical combined), but the incumbents are the strongest. POS-6 therefore pilots 300 to 500 pages before the end of phase 1 (Magic through Scryfall, subject to its terms; Old School RuneScape as the fallback) and lets gate B decide what is scaled.

### 1.3 Forecast

Monthly visits, Google and Bing combined for the organic rows. Month 1 is the month of the first production deployment. This is the planning forecast of EVD-1: the low, base and high columns are the 10th percentile, the median and the 90th percentile of the bottom-up model in `docs/research/09-evidence-demand-and-traffic-model.md` (40,000 simulated draws; sections 0 and 4). They are estimates, not measurements, and they are not scenarios that the plan can choose between. The model gives no figures for months other than these four. No document may state a higher expectation without citing new evidence (EVD-1).

| Month | Organic, low (10th percentile) | Organic, base (median) | Organic, high (90th percentile) | Total visits, low | Total visits, base | Total visits, high |
|---|---|---|---|---|---|---|
| 6 | 700 | 2,800 | 7,400 | 1,800 | 7,000 | 19,900 |
| 12 | 2,600 | 9,300 | 21,800 | 5,400 | 20,200 | 51,800 |
| 18 | 5,400 | 19,700 | 43,900 | 12,700 | 46,600 | 112,900 |
| 24 | 8,500 | 31,400 | 70,500 | 20,800 | 77,600 | 193,000 |

The earlier forecast in this section (base 15,000 organic visits at month 12 and 40,000 at month 18) sat near the model's 75th to 90th percentile and is withdrawn. SEO-3 states the expectation in one line: a 25 to 45 percent chance of 3,000 organic visits a month by month 9.

Benchmarks the forecast must stay consistent with:

- Domains under two years old hold 2.03 percent of top-ten positions and 1.42 percent of top-three positions (source: SE Ranking, 21 May 2026, 100,000 result pages). The earlier figure in this playbook, "domains under one year old hold 0.5 to 0.7 percent of top-ten positions", was not found on the source and is withdrawn. Of pages, 1.74 percent reach the top ten within a year (6.11 percent in a second sample of English pages; source: Ahrefs, May 2025). The young domains that do stand out have about 1,921 referring domains against a median of 45, so links, not age, are the constraint.
- pricempire.com, after several years, has between about 104,000 (Semrush, weighted to the United States) and about 200,000 organic visits a month, with authority score 39 and about 7,300 referring domains. tradeupspy.com has 40,000 to 100,000 with authority score 32. The model's 90th percentile at month 24 (70,500 organic visits) is still below both ranges' upper ends.
- The earlier competitor-research estimate of 30,000 to 150,000 total monthly visits in year one is replaced by EVD-1: 5,400 / 20,200 / 51,800 total visits at month 12.
- Base rates (judgement, grade D): 20 to 35 percent chance of 10,000 organic visits a month by month 12; 2 to 6 percent chance of 100,000 by month 18.

What the model assumes: demand of about 4 million reachable searches a month in Counter-Strike 2 (range 1.9 to 7.4 million, built from only 16 measured keyword volumes); the share of that demand for which the site holds a top-ten position (judgement, bounded by the indexation gate); the click-through table of section 1.1; a ratio of total to organic visits of 2.2 to 2.5 at the median; and a 15 percent chance that indexation stalls or the domain is demoted. It does not apply the falling trend of the game (players down about 23 percent in a year); a continued 20 percent yearly decline would cut the month-24 figures by about a third. The first inputs are replaced with measured data at gate A (section 10.4, EVD-4), and the forecast is re-run then and at gate B (EVD-5).

What separates the percentiles: the low column is what happens when indexation stalls near cohort 2 and no page earns links. Passing the high column requires at least two of: a tool that ranks in the top three for its head term, a retention product that lifts the ratio of total to organic visits to 4, a second-vertical pilot that works, or a market-moving event in which an index is cited. These are routes to the high case, not parts of the base case.

### 1.4 Policy risks and how the plan avoids them

| Risk | Evidence | How the plan avoids it |
|---|---|---|
| Scaled content abuse: many templated pages with no added value | Four August 2026 case studies; a site with 85 percent thin programmatic pages was demoted across the whole domain, including its human-written sections (source: Glenn Gabe) | SEO-1 and the indexation gate (SEO-2): a page enters the index only with its own computed data (the part that matters) and inside a measured cohort (the measuring instrument). Year-one ceiling of 20,000 to 50,000 indexable pages. |
| Pages that restate third-party data with affiliate links | A scraped affiliate catalogue lost more than 14,000 queries (same source) | Every indexable page shows at least two of: cross-market comparison, stored history, spread, liquidity, index membership, a calculation. Affiliate links carry `rel="sponsored nofollow"` and never change ordering (MON-5). |
| Near-permanent demotion | 82 percent of domains demoted by the March 2026 spam update had not returned after the next core update (source: SE Ranking) | Prune early (section 2.7). Never buy links. Never publish unreviewed generated prose (section 7.6). |
| Gambling and weapons adjacency | Google's restricted list for product snippets names gambling-related products and firearms and weapons; skins are not weapons, but titles contain "AK-47" and "knife" and the filter is automated | No gambling money or links (POS-5). `Product` markup on variant pages and cases only, each after a small-batch test (section 5.3). No forecast depends on a price rich result (SEO-4). |
| Frequent re-evaluation | Five spam updates and four or five core updates in 2026 | Annotate every update; no cohort opens while an update is rolling out or in the seven days after it ends. |

---

## 2. The indexation gate: operating procedure (SEO-2)

What the gate is for, as SEO-2 now reads. The gate has two halves with different evidence behind them (`docs/research/08-evidence-search.md` section 3):

- **The data-quality rule is the part that matters.** Google states that site-level quality decides how much of a site it indexes (grade A). Estimated chance that the quality rule raises the indexed share by 10 percentage points or more: 65 to 85 percent.
- **Gradual release has no proven search benefit.** Google has said twice that there is no reason to delay good content and that trickling pages often causes more problems than it solves; no controlled test shows that drip release raises the indexed share (estimated chance that timing alone does: 15 to 35 percent). The 70 percent threshold, the 14-day minimum and the cohort sizes are practitioner heuristics (Verify), not findings.
- **Cohorts are kept as the measuring instrument.** One sitemap file set per cohort makes indexed share, impressions, position and click-through readable per batch, which is what gate B and the optional checkpoint A of the decisions file need (EVD-5, EVD-4), and a bad template damages one batch instead of the whole catalogue. The timing half is tested by splitting cohort 3 at random between immediate and gradual release (VAL-E18 in the validation document); if timing shows no benefit, every page that passes the quality rule is released and only the per-batch measurement is kept.

Passing the weekly check of section 2.5 allows the next cohort to open. It does not decide scaling: whether to scale Counter-Strike 2, scale the second vertical, or stop and rethink is decided at gate B, 90 days and again 180 days after the first cohort is released, against the thresholds in `docs/14-assumptions-evidence-and-validation.md`.

### 2.1 The three index states

Every programmatic page has one stored index state. "Programmatic" means item, variant, case, collection, list (category and weapon), marketplace profile, comparison, index, movers, statistics and release pages.

| State | HTTP status | Robots meta | In sitemaps | Internal links to it |
|---|---|---|---|---|
| `Hidden` | 404 | not applicable | No | None |
| `NoIndex` | 200 | `noindex, follow` | No | Allowed |
| `Indexable` | 200 | `index, follow, max-image-preview:large` | Yes, in its cohort file | Required (section 6) |

A page is `Indexable` only when both conditions hold: (a) it passes the data-quality rule for its type, and (b) it belongs to a cohort that is open. Hand-written pages (home, game hub, tools, articles, glossary, methodology, about, press, legal) are not gated; they form "cohort 0" and are indexable when published.

### 2.2 Data-quality rule per page type

The authoritative rule for each page type is defined in the product specification. This playbook requires that each rule there is at least as strict as the floor below. The floor numbers are research heuristics: **Verify**, and keep them in configuration.

| Page type | Floor |
|---|---|
| Item | At least 30 days of stored price history; prices from at least 2 marketplaces, or 1 marketplace plus trading volume; an image; at least 1 inbound link from an indexable hub |
| Variant | The item floor for that variant alone, plus the demand test in section 2.4 |
| Case | The item floor, plus a complete contents list and a computed expected value; a capsule or package without published odds: prices for 90 percent of its items instead |
| Collection, list | At least 5 child pages that are `Indexable`, plus a computed aggregate (median price, 30-day change) |
| Marketplace profile | A verified fee schedule, at least 30 days of price-level data, at least 100 priced items |
| Comparison | Both marketplace profiles are `Indexable`; at least 100 items priced on both |
| Index | Published methodology page; at least 30 daily closes |
| Movers | At least 20 qualifying items in the window |
| Statistics, release | Human review recorded (section 7) |

A page that passes the rule but whose cohort is closed stays `NoIndex`. A page with no data at all stays `Hidden`.

### 2.3 Cohort sizes

Cohort sizes are the number of pages added, per SEO-2. "Doubling" means each cohort from the fourth onward is twice the previous one.

| Cohort | Pages added | Cumulative | Earliest opening |
|---|---|---|---|
| 0 | About 60 hand-written pages | not counted | Phase 0 to 1 |
| 1 | 300 | 300 | Phase 1 (weeks 2 to 6), on the weekly schedule of SEO-2 |
| 2 | 1,500 | 1,800 | When cohort 1 passes the weekly check |
| 3 | 5,000 | 6,800 | When cohort 2 passes |
| 4 | 10,000 | 16,800 | When cohort 3 passes |
| 5 | 20,000 | 36,800 | When cohort 4 passes |

Cohort 5 ends year one inside the 20,000 to 50,000 range in SEO-2. Cohort membership is stored per page and never changes.

The second-vertical pilot (POS-6) releases 300 to 500 pages before the end of phase 1. They are released as one batch with their own sitemap file set (SEO-5), so that gate B can compare indexed share and impressions per indexed page with Counter-Strike 2. The decisions file does not say whether these pages count toward the cohort sizes above; until it does, they are tracked as a separate pilot batch and the cohort table is unchanged. Their data-quality rule for a single-exchange game is in the product specification, section 2.7.

### 2.4 Order of entry

Until keyword data is bought (section 10.4, the optional checkpoint A of EVD-4; it may never be bought), items are ranked by a demand score computed daily by the worker. The weights are heuristics: **Verify**, configuration.

`demand score = 0.40 × percentile of 30-day trading volume in units + 0.25 × percentile of listing count across all marketplaces + 0.20 × percentile of median price + 0.15 × recency (1 if released in the last 90 days, else 0)`

Volume and listing count are proxies for how many people own and look up an item; price is a proxy for how much a searcher cares about the exact figure; recency captures release spikes.

| Cohort | Content | Why |
|---|---|---|
| 1 (300) | All category and weapon list pages (about 60: Verify the count from the catalogue); the 40 cases with the highest 30-day volume; the 20 collections with the highest summed demand score; the 3 launch indexes; gainers and losers; the 8 largest marketplace profiles; then items by demand score until the total is 300 (about 165) | Hubs must be indexed first so later pages are one click from an indexed hub. Cases are an open gap. The top items test the template on the pages most likely to earn impressions quickly. |
| 2 (1,500) | All remaining cases, capsules and collections; remaining marketplace profiles; comparison pages for the 10 marketplace pairs chosen in section 7.3; then items by demand score | Completes every hub level and takes the top of the skin catalogue. |
| 3 (5,000) | All remaining skins, knives and gloves (one page per skin); all agents; then stickers by demand score | Completes one-URL-per-skin coverage. |
| 4 (10,000) | Remaining stickers, charms, patches, music kits; the first variant pages | Lower demand per page; only after the template is proven. |
| 5 (20,000) | The vertical chosen at gate B and further economies in measured order (POS-6), each in the same order: hubs, containers, items by demand score; more variant pages | New page count comes from new economies, not from multiplying variants. The full catalogue of any vertical is released only after gate B (EVD-3). |

Variant pages enter a cohort only if at least one of these holds: the variant has had 10 or more Search Console impressions in 28 days on its parent item's URL for queries that name the variant; the item is a knife or glove; the variant's median price is above 500 United States dollars. (Thresholds: Verify.)

A release page and the pages for a newly released case and its items skip the queue: they are added to the currently open cohort on release day, up to 60 pages per release, without counting toward the cohort size. Their data-quality rule for the first 30 days replaces "30 days of history" with "all history since release", as defined in the product specification.

### 2.5 The weekly check

Run every Monday. One cohort sitemap file set per cohort (section 4.7) makes each measurement a direct read.

| Measurement | Where to read it | Threshold to open the next cohort |
|---|---|---|
| Indexed share = indexed URLs ÷ submitted URLs | Search Console, Page indexing report filtered to the cohort sitemap | At least 70 percent (SEO-2) |
| "Crawled - currently not indexed" share of the cohort | Same report | At most 20 percent (Verify) |
| "Discovered - currently not indexed" share | Same report | Falling week on week |
| Spot check of 200 random cohort URLs | URL Inspection API (quota about 2,000 a day per property: Verify) | Agrees with the report within 10 percentage points |
| Cohort age | Release date | At least 14 days |
| Googlebot responses with status 5xx or 429 in the last 7 days | Crawler hit recording (`crawler_hits_daily`) | Below 0.5 percent |
| Median origin response time to Googlebot | Crawler hit recording (`crawler_hits_daily`) | Below 200 milliseconds |
| Core Web Vitals for the cohort's templates | Search Console Core Web Vitals report | No template in "Poor" |
| Google update status | Google Search Status Dashboard | No core or spam update rolling out, and 7 days since the last one ended |

If every row passes, the next cohort may open that day (subject to gate B for any cohort that scales a vertical; see the start of section 2): set the state of its pages to `Indexable`, publish its sitemap files, and send IndexNow. If the indexed share is between 40 and 70 percent, hold and re-check next Monday. Record each weekly check as one row in `docs/tasks/done/indexation-log.md`.

### 2.6 When indexation stalls

A stall is an indexed share below 40 percent four weeks after release, or a "Crawled - currently not indexed" share above 30 percent at any check. Then:

1. Freeze: open no cohort. Change nothing in bulk for the first week; measure.
2. Classify the non-indexed URLs. Mostly "Discovered" means a crawl-demand problem: check inbound link counts (section 6.6), response times and server errors; add the pages to "top by volume" and "new" modules on indexed hubs. Mostly "Crawled" means a quality judgement: go to step 3.
3. Compare 20 indexed and 20 non-indexed pages of the same type side by side. Record which data elements differ (history length, marketplace count, text length, link count).
4. Raise the data-quality rule in the product specification so the weak group fails it. Those pages return to `NoIndex`.
5. Improve the template if the weak group is the majority: add a missing unique-value element, lengthen the data summary, add link modules.
6. Re-measure for four more weeks. Resume only when the remaining cohort reaches 70 percent.
7. If two consecutive stalls occur, halve the size of every later cohort.

### 2.7 Pruning

Run monthly. A page returns to `NoIndex` (served, `noindex, follow`, removed from its sitemap file on the next build, IndexNow sent) when any of these is true:

- It has failed its data-quality rule for 14 consecutive days.
- It has been `Indexable` for 90 days, is reported as not indexed, and has had zero impressions in those 90 days.
- It has been indexed for 180 days with zero clicks and fewer than 10 impressions, and is not a hub.

Pruned pages keep their URL (URL-5) and their internal links. A pruned page may re-enter only through a later cohort. Pruned pages are subtracted from both sides of the indexed share.

---

## 3. On-page rules per page type

### 3.1 Global rules

- Title tag: 30 to 60 characters. Append ` - Virtual Economy Index` only when the result stays within 60 characters. When a pattern exceeds 60, drop elements in this order: the game tag `(CS2)`, then the last listed noun. No prices, dates or counts that change daily in titles.
- Meta description: 120 to 155 characters, one or two full sentences, built from the page's data, different on every page.
- Exactly one H1 per page. Headings descend without skipping levels. H2 texts are fixed per template and listed below.
- Every indexable page has a visible "Daily data updated {date and time} UTC" line (UTC is Coordinated Universal Time, the label fixed by `docs/09-interface-design-system.md` section 5.4) inside a `<time datetime>` element near the H1. It equals the sitemap `lastmod` and structured-data `dateModified` (section 4.7). Live prices additionally show their own observed time and source (DATA-3).
- Prices in HTML are in United States dollars (URL-3).

### 3.2 Title, description and H1 patterns

| Page type | Title pattern | Meta description pattern | H1 |
|---|---|---|---|
| Home | `Virtual Economy Index: Virtual Item Prices and Indexes` | Fixed, hand-written | `Virtual Economy Index` |
| Game hub | `CS2 Skin Prices and Market Indexes` | `Live Counter-Strike 2 skin prices from {n} marketplaces, the VEI CS2 100 index, today's movers and free trading calculators.` | `Counter-Strike 2 skin prices` |
| List | `{Weapon} Skins: Prices for All {count} Skins (CS2)`; a group that holds no skins has its own name, `Stickers: Prices for All {count} Stickers (CS2)` | `All {count} {weapon} skins from ${low} to ${high}, with 30-day change, cheapest marketplace and liquidity for each.` | `{Weapon} skins and prices` |
| Item | `{Item} Price, Chart and Markets (CS2)` | `{Item} costs from ${low} across {n} marketplaces. See {history length} of price history, the spread between markets and every exterior.` (an item with one version: the number of listings instead of the exteriors) | `{Item}` |
| Variant | `{Item} ({Variant}) Price and Chart (CS2)` | `{Item} in {variant} costs from ${low} on {cheapest marketplace}. Compare {n} marketplaces and see price history.` | `{Item} ({Variant})` |
| Case | `{Case} Price, Contents and Expected Value (CS2)` | `{Case} costs ${price}. It contains {count} items; see each item's price and the computed expected value.` | `{Case}` |
| Collection | `{Collection}: All Skins and Prices (CS2)` | `All {count} skins in {collection} by rarity, with prices from ${low} to ${high} and 30-day change.` | `{Collection}` |
| Movers | `Biggest CS2 Skin Price Gainers: 24 Hours, 7 and 30 Days` | `The CS2 skins that rose most in price, filtered for real trading volume. Updated daily.` | `CS2 price gainers` |
| Tool | Hand-written, begins `CS2 {Tool name}` | Hand-written, states what it computes and that no sign-in is needed | `CS2 {tool name}` |
| Marketplace | `{Marketplace} Fees, Price Level and Liquidity` | `{Marketplace} charges {fee}% to sell. Its prices are {x}% {above or below} the cross-market median across {n} items.` | `{Marketplace}` |
| Comparison | `{A} vs {B}: Fees, Prices and Liquidity Compared` | `{A} is cheaper on {x}% of {n} items priced on both. Compare seller fees, payout methods and listing depth.` | `{A} vs {B}` |
| Index | `{Index name}: Value Today, Chart and Constituents` | `{Index name} tracks {definition in 8 words}. See the daily close, history and every constituent with its weight.` | `{Index name}` |
| Statistics | `{Topic} Statistics {Year}` | Hand-written, includes 2 figures | `{Topic} statistics {year}` |
| Release | `{Release name}: All Skins, Prices and Release Date` | `{Release name} was released on {date} with {count} new skins. Live prices for every item, updated hourly.` | `{Release name}` |
| Article | Hand-written | Hand-written | Article headline |
| Glossary | `{Term}: Meaning in CS2 Trading` | First sentence of the definition, trimmed | `{Term}` |
| Methodology | `How {Metric} Is Calculated - Methodology` | Hand-written | `How {metric} is calculated` |

### 3.3 Heading structure and above-the-fold elements

"Above the fold" means within the first 700 pixels on a 390-pixel-wide phone. Each programmatic page must show there the H1, the freshness line and the listed unique-value elements (SEO-1), all as server-rendered text.

| Page type | Above the fold | H2 sections, in order |
|---|---|---|
| Item | Cross-market reference price; 7-day and 30-day change; cheapest marketplace with price; spread between cheapest and dearest marketplace; server-drawn sparkline | Price by marketplace; Price history; Variants; Data summary; Liquidity and volume; Contained in; Tools for this item; Related items |
| Variant | Same as item, for the variant, plus a link to the parent item | Price by marketplace; Price history; Other variants; Data summary |
| Case | Case price; computed expected value and its ratio to price; drop status; 30-day change | Contents by rarity; Expected value; Price history; Price by marketplace; Data summary; Related cases |
| Collection, list | Count of items; median price; 30-day change of the group; cheapest and most expensive item | Items (table); Group summary; Related groups |
| Marketplace | Seller fee; price level against the cross-market median; number of items priced; liquidity score | Fees; Price level; Coverage; Compare with |
| Comparison | A two-column table: fee, price level, items priced, share of items where each is cheaper | Fees; Prices; Liquidity; Method |
| Index | Daily close; 1-day, 30-day and 1-year change; chart; date of the close | Chart; Constituents; Methodology summary; Cite this index |
| Movers | The first 10 rows of the table | Gainers or losers table; How movers are filtered |
| Tool | The working calculator (no advertising above it on mobile, MON-4) | How it works; Worked example; Related tools |
| Release | Release date; item count; price table of new items | New items; The case or collection; What changed; Related |

### 3.4 Minimum text and data-driven sentences

Tables and numbers are the content. Prose exists only where there is something to say.

- Item, variant and case pages carry a "Data summary" of 3 to 6 sentences (60 to 150 words). Collection and list pages carry 2 to 4 sentences. No other generated prose is allowed on programmatic pages.
- Each sentence comes from a template family. A family has a condition on the data and at least 4 phrasings. The phrasing is chosen by a stable hash of the page identifier, so a page keeps its wording between renders while neighbouring pages differ.
- A sentence is emitted only if its condition is true and its numbers exist. A page with fewer than 3 qualifying sentences fails the data-quality rule.
- No sentence may contain only catalogue facts (name, weapon, rarity). Each must contain at least one number computed by the site.
- A unit test per family asserts that across 500 random items no single phrasing appears on more than 40 percent of pages.

Example families for an item page:

1. Trend (condition: 30-day change beyond ±3 percent): "Over the last 30 days the reference price of the {item} has {risen|fallen} {x} percent, from ${a} to ${b}."
2. Trend, flat (condition: within ±3 percent): "The reference price of the {item} is ${b}, {x} percent away from where it stood 30 days ago."
3. Cheapest marketplace (condition: 2 or more marketplaces): "{Marketplace} currently has the lowest ask for the {item} at ${low}, {x} percent below the lowest ask on {other marketplace}."
4. Position in group (condition: collection has 5 or more priced items): "It is the {ordinal} most expensive of the {n} skins in {collection}, and costs {x} times the collection median."
5. Liquidity (condition: volume known): "About {n} units changed hands in the past week, placing it in the top {p} percent of CS2 skins by trading volume."

Example families for a case page:

1. Expected value: "At today's prices the contents of one {case} are worth ${ev} on average against a case price of ${price}, a return of {x} percent before the key cost."
2. Supply status: "The {case} {is in the active drop pool|left the drop pool on {date}}, and its price has {risen|fallen} {x} percent since then."
3. Value concentration: "{x} percent of the expected value comes from {n} items; the {top item} alone accounts for {y} percent."

### 3.5 Images and alt text

Every image has explicit `width` and `height`. Alt text patterns:

| Image | Alt text |
|---|---|
| Item image | `{Item} skin for Counter-Strike 2` (variant pages add `, {variant}`) |
| Case image | `{Case} for Counter-Strike 2` |
| Sparkline | `{Item} price over the last 30 days: {risen|fallen} {x} percent` |
| Server-drawn chart | `{Subject} price history from {start date} to {end date}`; the same data follows as a table |
| Marketplace logo inside a link | The marketplace name only |
| Decorative icon | Empty `alt=""` |

### 3.6 Canonical and robots meta

- Every `Indexable` page has a self-referencing absolute canonical: `https://virtualeconomyindex.com` plus the lowercase path with trailing slash.
- A URL with `sort`, filter, `window`, `range` or tracking parameters has its canonical set to the bare URL (URL-4). A URL whose only parameter is `page` with a value of 2 or more is self-canonical. `?page=1` redirects with 301 to the bare URL.
- Variant pages of an item with several versions are self-canonical, never canonical to the parent. While `NoIndex` they carry `noindex, follow` (URL-2).
- The variant page of an item with only one version, and in a game with its own currency the page of the version the item page shows, repeats the item page. It never enters a sitemap, and while the item page is `Indexable` it carries `index, follow` and a canonical to the item page.
- A `noindex` page keeps a self-canonical. Never combine `noindex` with a canonical that points elsewhere.
- `/account/` and `/search/` send `noindex, nofollow`. There is no staging host (MIN-3).
- Never use `nosnippet`, `max-snippet` or `noarchive`. Pages must be snippet-eligible to appear in artificial intelligence features.

### 3.7 Open Graph and social cards

Every page emits: `og:site_name` (Virtual Economy Index), `og:type` (`article` for articles, statistics and release pages, otherwise `website`), `og:title` (the title without the brand suffix), `og:description` (the meta description), `og:url` (the canonical), `og:image`, `og:image:width` 1200, `og:image:height` 630, `og:image:alt`, `og:locale` (`en_US`), `twitter:card` (`summary_large_image`). Articles add `article:published_time`, `article:modified_time` and `article:author`.

The image is a server-generated card of 1200 by 630 pixels showing the name, reference price, 30-day change and a chart, cached for 24 hours. It carries no item art until the question in `docs/08-data-sources-and-compliance.md` section 2.2 is settled. Until the generator exists, every page uses one static site card.

---

## 4. Technical specification

### 4.1 Rendering

All indexable content (current prices, statistics, tables, data summary, internal links, structured data) is in the first HTML response (TECH-2). Most artificial intelligence crawlers do not run JavaScript (Verify: title-level evidence). The interactive chart may load later (TECH-7), but the server-drawn chart and a table of 7, 30, 90 and 365-day values are always in the HTML. Navigation uses real `<a href>` elements only. Client-side currency conversion never changes the HTML that crawlers receive or the structured data (URL-3).

### 4.2 Status codes

| Status | When |
|---|---|
| 200 | `Indexable` and `NoIndex` pages; delisted or untradable items, which keep their page with the last known price, history and a visible status (URL-5) |
| 301 | `www` to the root host (HOST-4); HTTP to HTTPS; missing trailing slash; uppercase letters in the path; a renamed or merged slug found in the redirect table; `?page=1`; a comparison in non-alphabetical order to the alphabetical URL |
| 304 | A conditional request (`If-None-Match` or `If-Modified-Since`) when the page is unchanged |
| 404 | Unknown URLs; `Hidden` pages; filter combinations with no results (URL-4); page numbers beyond the last page |
| 410 | A page that was once `Indexable` or `NoIndex` and was created in error; it is removed from sitemaps and sent to IndexNow |
| 503 with `Retry-After` | Maintenance. Never serve an error message with status 200. |

Never use 302 for a permanent move, and never redirect a dead page to the home page or a hub.

### 4.3 Redirects and normalisation

- The redirect table stores old path, new path and creation date, and exists before the first page is released (URL-5). The slug-generation code writes a row whenever a released slug changes.
- All normalisations are applied together and answered with one 301 to the final URL. Chains are a defect; a test asserts one hop for `http://www.../CS2/Items/AK-47-Redline`.
- Redirect targets that later move are rewritten in the table so that every row points at a final URL.
- Paths are lowercase with a trailing slash. Requests for file-like paths (`.xml`, `.txt`, assets) are exempt from the trailing-slash rule.

### 4.4 Query parameters and pagination

- Allowed parameters on public pages: `page`, `sort`, `window`, `range`, the filter parameters defined in the product specification, and `utm_*`. Parameters are emitted in alphabetical order. Unknown parameters are ignored, and the canonical points to the bare URL.
- Internal links never contain parameters other than `page`. Sort and filter controls are forms or links with `rel="nofollow"`.
- List pages show 50 items per page (product specification section 3.3). Pages are linked with plain links to every page number when there are 10 or fewer pages, otherwise first, last and two either side. `rel="prev"` and `rel="next"` are not emitted.
- Page 2 and later: self-canonical, title suffixed ` - Page {n}`, indexable, not in sitemaps.

### 4.5 robots.txt

Full proposed content for `virtualeconomyindex.com`. The longest matching rule wins, so the `Allow` lines override `Disallow: /*?` for a lone `page` parameter and for campaign parameters.

```
# virtualeconomyindex.com
User-agent: *
Disallow: /account/
Disallow: /search/
Disallow: /go/
Disallow: /api/
Disallow: /embed/
Disallow: /*?
Allow: /*?page=
Disallow: /*?page=*&
Allow: /*?utm_

# Retrieval crawlers of artificial intelligence assistants (decision SEO-6)
User-agent: OAI-SearchBot
User-agent: ChatGPT-User
User-agent: PerplexityBot
User-agent: Perplexity-User
User-agent: Claude-SearchBot
User-agent: Claude-User
Disallow: /account/
Disallow: /search/
Disallow: /go/
Disallow: /api/
Disallow: /embed/
Disallow: /*?
Allow: /*?page=
Disallow: /*?page=*&
Allow: /*?utm_

# Training crawlers: allowed on public pages
User-agent: GPTBot
User-agent: ClaudeBot
User-agent: Google-Extended
User-agent: CCBot
User-agent: Applebot-Extended
Disallow: /account/
Disallow: /search/
Disallow: /go/
Disallow: /api/
Disallow: /embed/
Disallow: /*?
Allow: /*?page=
Disallow: /*?page=*&
Allow: /*?utm_

Sitemap: https://virtualeconomyindex.com/sitemap.xml
```

Notes:

- SEO-6 allows both retrieval crawlers and training crawlers. The paid dataset is protected by authentication and rate limits, not by robots.txt.
- `/go/` (outbound redirects) is disallowed for every crawler (section 5 of the decisions file). `/share/` is not disallowed, so that its `noindex` can be read.
- Confirm each crawler's current user-agent token on its vendor's documentation before launch (Verify).
- CSS, script and image paths are never disallowed.
- The data interface lives under `/api/` and embeddable widgets under `/embed/` on the main domain (HOST-4); both are disallowed for every crawler. If the human-readable API documentation is served under `/api/`, its path gets an `Allow` line in each group. There is no `api` or `staging` subdomain.
- Crawlers are rate-limited at the origin by verified user agent so that none can exhaust the server; the limiter answers 429 with `Retry-After`.

### 4.6 Sitemap index

- `/sitemap.xml` is a sitemap index. Child files live under `/sitemaps/`.
- File naming: `/sitemaps/{section}-cohort-{nn}-{part}.xml` for gated pages, for example `/sitemaps/cs2-items-cohort-01-1.xml`, `/sitemaps/cs2-cases-cohort-02-1.xml`. Ungated sections use `/sitemaps/{section}-{part}.xml`: `pages` (pages without a row in `page_index_states`), `static`, `cs2-tools`, `learn`, `glossary`, `methodology`, `cs2-updates`.
- At most 10,000 URLs per file (SEO-5). A URL stays in the same file for life, so per-file coverage is comparable over time; new parts are appended.
- Included: only `Indexable` pages that return 200 and are self-canonical. Excluded: `NoIndex`, `Hidden`, variant pages not yet released, URLs with parameters, redirects.
- Each `<url>` has `<loc>` and `<lastmod>` only. `priority` and `changefreq` are not emitted.
- Sitemap sections register through an interface (REPO-3, `ISitemapSectionProvider` in `docs/06-architecture.md` section 2.3). The worker assigns each page to its file (`SitemapAssignmentJob`); the web application streams each file from that assignment with the `Sitemap` cache policy (3600 seconds).
- The index is referenced in robots.txt and submitted once in Search Console (Bing Webmaster Tools is an optional later addition, HOST-7; Bing already learns of URLs through IndexNow). Each cohort file is also submitted individually in Search Console so that the Page indexing report can be filtered by it.

### 4.7 The lastmod rule

One value per page, `content modified time`, drives the visible "Daily data updated" line, the sitemap `lastmod`, structured-data `dateModified`, and the `Last-Modified` header. For programmatic pages it is set by the daily rollup, at most once per day, and only if a displayed daily value changed. For hand-written pages it is set when the Markdown content changes. A deployment or template change never updates it.

### 4.8 IndexNow

1. Generate a key of 32 hexadecimal characters; serve it at `/{key}.txt`. Store the key in configuration.
2. The worker keeps a queue of URLs. Events that enqueue a URL: the page becomes `Indexable`; the page returns to `NoIndex` or receives 410; a redirect is created (enqueue the old and new URL); a hand-written page is published or edited; the daily close of an `Indexable` page moves by 5 percent or more, or a marketplace is added or removed (Verify the 5 percent threshold).
3. Every 15 minutes the worker posts the queue to `https://api.indexnow.org/indexnow`, at most 10,000 URLs per request, and at most once per URL per day.
4. A response of 200 or 202 clears the batch. A 429 response is retried with backoff. A 403 or 422 response raises an alert, because it means the key file is wrong.
5. Google does not take part in IndexNow. Google's Indexing API must not be used: it is restricted to job postings and livestreams.

### 4.9 HTTP caching and the output cache

Every HTML response carries a strong `ETag` and `Last-Modified` and honours conditional requests with 304. The exact durations are heuristics: Verify and tune.

The durations are owned by `docs/06-architecture.md` section 3.3 (policies `Home`, `GameHub`, `ItemList`, `ItemPage`, `Marketplace`, `Index`, `Tool`, `Editorial`, `Sitemap`); the table repeats its shared-cache values, which the in-process output cache uses as its lifetimes (HOST-2).

| Response | Shared-cache lifetime (`s-maxage`, seconds) |
|---|---|
| Home | 60 |
| Game hub | 120 |
| List, movers | 300 |
| Item, variant, case, collection | 300, with `stale-while-revalidate=86400` |
| Index | 300 |
| Marketplace, comparison | 600 |
| Tool page | 300 |
| Article, glossary, methodology, statistics, release, legal, about | 3600; a release page that changes is evicted from the output cache when its content is imported |
| `/account/`, `/search/`, `/go/`, any response that sets a cookie | `private, no-store` |
| Fingerprinted assets | `public, max-age=31536000, immutable` |
| Sitemaps, robots.txt | `public, max-age=3600` |

Output cache (HOST-2): there is no content delivery network at launch; ASP.NET Core output caching in the one process caches every `GET` or `HEAD` response for a public path that does not start with `/account/`, `/search/`, `/health`, `/owner/`, `/go/` or `/webhooks/`, with the lifetimes above, and the cache key ignores cookies. Public HTML is byte-identical for every visitor, signed in or not: the session cookie is scoped to `/account` and personal elements load by script, so nobody bypasses the cache on public pages. Theme and currency are applied on the client. This keeps a later Cloudflare cache rule a configuration change (MIN-6), not part of the launch.

### 4.10 Core Web Vitals

Google's "good" thresholds at the 75th percentile of field data are unchanged in 2026: largest contentful paint at most 2.5 seconds, interaction to next paint at most 200 milliseconds, cumulative layout shift at most 0.1 (source: Google documentation through a secondary source). Internal build targets, measured in the laboratory on a throttled mid-range phone profile: 1.8 seconds, 150 milliseconds, 0.05 (Verify: heuristic). Time to first byte at the 75th percentile is under 800 milliseconds.

Budget rules that protect the targets:

1. At most 100 KB compressed first-party script and 30 KB compressed CSS per page (TECH-6). The build fails when exceeded.
2. The largest element above the fold is text or the item image. The item image is preloaded with `fetchpriority="high"`, at most 60 KB, with `width` and `height`.
3. Every enabled advertising slot reserves its fixed height; a disabled slot takes no space (MON-7). Advertising script loads after first paint; slots below the fold load lazily; no interstitial on entry from search.
4. The interactive chart library loads only when the chart nears the viewport (TECH-7).
5. Fonts are self-hosted, at most 2 files, `font-display: swap`, with a metric-matched fallback.
6. No third-party script in the document head. No client-side rendering of anything above the fold.
7. An end-to-end test per template asserts laboratory layout shift below 0.05 and HTML weight under 60 KB compressed (`docs/06-architecture.md` section 10).

### 4.11 Removed items

| Situation | Response |
|---|---|
| Item delisted, untradable or no longer dropping | 200; history kept; status badge; stays `Indexable` while it passes the data-quality rule with history standing in for current listings |
| Item renamed or merged by the game | 301 from the old slug, permanently |
| Page created in error | 410; removed from the sitemap; IndexNow sent |
| Marketplace closes | Profile stays at 200 with a "closed on {date}" notice; comparison pages that include it return to `NoIndex` |

### 4.12 Languages

English only for the first six months (TECH-12). Later languages use path prefixes (URL-6). Translation is conditional (EVD-3; phase table): the first translated language is released in phase 4 only if the German test passes. The test (VAL-E14 in `docs/14-assumptions-evidence-and-validation.md`, which owns its design and thresholds) publishes the 50 English pages with the most clicks in German under `/de/` and compares German clicks and indexed share with the English counterparts over 90 days. The evidence for translation is weak: item names are searched in English, visitors from the target countries already reach the English pages, and the estimated chance that four languages add 20 percent or more to organic visits within six months is 20 to 40 percent. If the test passes, the candidate order after German is Brazilian Portuguese, Polish and Turkish, then Russian in phase 5 (`docs/04-traffic-growth-and-retention-playbook.md` section 12). Spanish, Chinese and Danish are not planned. (The order follows audience shares from Semrush, which undercount Russia and China: Verify.)

- A language launches for a page set only when the English version of that set is at least 70 percent indexed, and it passes through its own cohorts starting at 300.
- `hreflang` annotations live in the XML sitemaps, not the HTML head. They are reciprocal and self-referencing and include `x-default` pointing to English.
- Item names stay in English. A translated page must differ materially: translated interface, translated data summary, local default currency in visible text. Structured data stays in United States dollars.
- No redirect by location or browser language; a dismissible banner suggests the language.
- Russian additionally requires Yandex Webmaster.

---

## 5. Structured data

### 5.1 Types and properties per page type

All structured data is JSON-LD in the server-rendered HTML, one `@graph` per page. Every value must also be visible on the page.

| Page type | Types | Properties to emit |
|---|---|---|
| Every page | `BreadcrumbList` | `itemListElement` with `position`, `name`, `item` |
| Home | `Organization`, `WebSite` | See 5.7 |
| Item (multi-variant page) | `WebPage` | `url`, `name`, `description`, `dateModified`, `isPartOf`. No `Product` and no `AggregateOffer`: Google does not allow one `AggregateOffer` across variants (SEO-4) |
| Released variant | `WebPage`, `Product`, `AggregateOffer`; `Product` only for the test batch until the test of 5.3 is read | `WebPage`: `url`, `name`, `dateModified`, `isPartOf`, `mainEntity`. `Product` (one named variant): `name`, `description`, `image`, `url`, `category`, `additionalProperty`. `AggregateOffer` (that variant across marketplaces): `lowPrice`, `highPrice`, `priceCurrency`, `offerCount` |
| Case | `WebPage`; `Product` only for the test batch (5.3) | As released variant (a case has exactly one variant) |
| Collection, list, movers | `CollectionPage`, `ItemList` | `name`, `url`, `dateModified`; `ItemList` with `numberOfItems` and one `ListItem` per row shown, at most 50 (`position`, `url`, `name`) |
| Index, statistics | `WebPage`, `Dataset` | See 5.4 |
| Article, release, methodology | `Article` | See 5.5 |
| Glossary term | `DefinedTerm` inside `WebPage` | `name`, `description`, `inDefinedTermSet` |
| Marketplace, comparison, tool | `WebPage` | `url`, `name`, `description`, `dateModified` |
| Author | `ProfilePage`, `Person` | `name`, `url`, `jobTitle`, `sameAs` |

`Dataset`, `ItemList`, `DefinedTerm` and `ProfilePage` are the types SEO-4 leaves to this playbook. `Dataset` has no rich result in main search; it feeds Google Dataset Search and helps data journalists (Verify its current status).

Rules: one currency per URL, always United States dollars. `offers` without ratings can raise a warning and is still valid. Never emit `review` or `aggregateRating`: the site has no genuine ratings. `SoftwareApplication` is not used on tools for the same reason. A variant with a single marketplace still uses `AggregateOffer` with `offerCount` 1. `Product` appears on variant pages and case pages only, one product per page, never on the multi-variant item page. Google's restricted list for product snippets names firearms and weapons and gambling-related products, so a price rich result may never appear on these pages; it is a bonus, and no forecast depends on it (SEO-4).

### 5.2 Item page example

The multi-variant item page carries `WebPage` (and its `BreadcrumbList`, section 5.6) and no `Product` markup (SEO-4):

```json
{
  "@context": "https://schema.org",
  "@graph": [
    {
      "@type": "WebPage",
      "@id": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/",
      "url": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/",
      "name": "AK-47 | Redline Price, Chart and Markets (CS2)",
      "description": "AK-47 | Redline is a Classified rifle skin for Counter-Strike 2 from The Phoenix Collection, priced on 14 marketplaces.",
      "dateModified": "2027-03-14T00:10:00Z",
      "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" }
    }
  ]
}
```

A released variant page describes one named variant across marketplaces:

```json
{
  "@context": "https://schema.org",
  "@graph": [
    {
      "@type": "WebPage",
      "@id": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/field-tested/",
      "url": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/field-tested/",
      "name": "AK-47 | Redline (Field-Tested) Price and Chart (CS2)",
      "dateModified": "2027-03-14T00:10:00Z",
      "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" },
      "mainEntity": { "@id": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/field-tested/#product" }
    },
    {
      "@type": "Product",
      "@id": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/field-tested/#product",
      "name": "AK-47 | Redline (Field-Tested)",
      "description": "AK-47 | Redline (Field-Tested) is a Classified rifle skin for Counter-Strike 2 from The Phoenix Collection, priced on 14 marketplaces.",
      "image": "https://virtualeconomyindex.com/images/cs2/items/ak-47-redline.webp",
      "url": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/field-tested/",
      "category": "Counter-Strike 2 > Rifles > AK-47",
      "additionalProperty": [
        { "@type": "PropertyValue", "name": "Rarity", "value": "Classified" },
        { "@type": "PropertyValue", "name": "Exterior", "value": "Field-Tested" },
        { "@type": "PropertyValue", "name": "Collection", "value": "The Phoenix Collection" }
      ],
      "offers": {
        "@type": "AggregateOffer",
        "priceCurrency": "USD",
        "lowPrice": "28.90",
        "highPrice": "33.75",
        "offerCount": 1240
      }
    }
  ]
}
```

`lowPrice` and `highPrice` are the lowest and the highest of the marketplaces' lowest asks for this one variant. They never span exteriors or StatTrak and normal forms: Google's documentation says not to use `AggregateOffer` to describe a set of product variants. `offerCount` is the number of listings of this variant across marketplaces. The variant slug and the values in these examples are illustrative.

### 5.3 Case page: caution and test procedure

Google's product snippet policy restricts content related to firearms and weapons and to gambling-related products (documentation updated 8 September 2026). Weapon cases may be read as gambling-adjacent, and skin pages carry titles such as "AK-47" and "knife" that an automated filter may read as weapons. Eligibility is confirmed by the documentation; whether a price ever shows on these pages is unknown (estimated chance that a price shows for at least 30 percent of indexed pages within six months: 35 to 60 percent). A price rich result is a bonus, and no forecast in any document depends on it (SEO-4). Procedure for cases (SEO-4):

1. In cohort 1, choose 10 of the 40 cases at random as the test batch. They emit the `Product` block below. The other 30 emit `WebPage` and `BreadcrumbList` only.
2. The markup describes the case as a tradable item. It never contains odds, expected value, return figures, or the words "open", "unbox" or "win".
3. After 28 days compare the groups: indexed share, impressions, the Search Console "Product snippets" report, and any manual action.
4. Roll out to all cases only if the test batch is indexed at a share no more than 5 percentage points below the control group and there is no manual action or policy warning. Otherwise remove the markup from all cases and record the result in the decisions file.
5. `Product` markup is never placed on the case return calculator or any odds page.
6. Variant pages follow the same procedure when the first variant pages are released (section 2.4): a random test batch of 50 released variant pages emits the `Product` block of section 5.2 and the remaining released variants emit `WebPage` and `BreadcrumbList` only, until the comparison is read. The roll-out rule adds one condition: any weapons or gambling policy warning in Search Console removes the markup from every page. Batch size, duration and thresholds are owned by `docs/14-assumptions-evidence-and-validation.md` (VAL-E04, which reads the result 60 days after indexation). Because variant pages are released late, skin pages carry no `Product` markup at all in the first cohorts.

```json
{
  "@context": "https://schema.org",
  "@graph": [
    {
      "@type": "WebPage",
      "@id": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/",
      "url": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/",
      "name": "Kilowatt Case Price, Contents and Expected Value (CS2)",
      "dateModified": "2027-03-14T00:10:00Z",
      "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" },
      "mainEntity": { "@id": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/#product" }
    },
    {
      "@type": "Product",
      "@id": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/#product",
      "name": "Kilowatt Case",
      "description": "Kilowatt Case is a tradable Counter-Strike 2 container listing 17 weapon skins, priced on 12 marketplaces.",
      "image": "https://virtualeconomyindex.com/images/cs2/cases/kilowatt-case.webp",
      "url": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/",
      "category": "Counter-Strike 2 > Containers",
      "offers": {
        "@type": "AggregateOffer",
        "priceCurrency": "USD",
        "lowPrice": "0.61",
        "highPrice": "0.88",
        "offerCount": 52140
      }
    }
  ]
}
```

### 5.4 Index page example

```json
{
  "@context": "https://schema.org",
  "@graph": [
    {
      "@type": "WebPage",
      "@id": "https://virtualeconomyindex.com/indexes/cs2-100/",
      "url": "https://virtualeconomyindex.com/indexes/cs2-100/",
      "name": "VEI CS2 100: Value Today, Chart and Constituents",
      "dateModified": "2027-03-14T00:10:00Z",
      "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" },
      "mainEntity": { "@id": "https://virtualeconomyindex.com/indexes/cs2-100/#dataset" }
    },
    {
      "@type": "Dataset",
      "@id": "https://virtualeconomyindex.com/indexes/cs2-100/#dataset",
      "name": "VEI CS2 100",
      "description": "Daily closing value of the VEI CS2 100, an index of 100 Counter-Strike 2 skins weighted by listed market capitalisation, calculated from prices on multiple marketplaces.",
      "url": "https://virtualeconomyindex.com/indexes/cs2-100/",
      "creator": { "@id": "https://virtualeconomyindex.com/#organization" },
      "license": "https://virtualeconomyindex.com/legal/terms/",
      "isAccessibleForFree": true,
      "temporalCoverage": "2027-01-01/..",
      "dateModified": "2027-03-14T00:10:00Z",
      "variableMeasured": "Index value in United States dollars",
      "measurementTechnique": "https://virtualeconomyindex.com/methodology/cs2-100/",
      "distribution": {
        "@type": "DataDownload",
        "encodingFormat": "text/csv",
        "contentUrl": "https://virtualeconomyindex.com/api/v1/indexes/cs2-100/history.csv"
      }
    }
  ]
}
```

The `distribution` block is emitted only once the download exists.

### 5.5 Article example

```json
{
  "@context": "https://schema.org",
  "@type": "Article",
  "@id": "https://virtualeconomyindex.com/learn/how-steam-market-fees-work/#article",
  "mainEntityOfPage": "https://virtualeconomyindex.com/learn/how-steam-market-fees-work/",
  "headline": "How Steam Community Market fees work",
  "description": "What the Steam Community Market deducts from a sale, with worked examples.",
  "image": ["https://virtualeconomyindex.com/images/learn/how-steam-market-fees-work.webp"],
  "datePublished": "2027-01-20T09:00:00Z",
  "dateModified": "2027-02-11T14:30:00Z",
  "author": {
    "@type": "Person",
    "name": "{Author name}",
    "url": "https://virtualeconomyindex.com/authors/{name}/"
  },
  "publisher": { "@id": "https://virtualeconomyindex.com/#organization" }
}
```

### 5.6 Breadcrumb example

```json
{
  "@context": "https://schema.org",
  "@type": "BreadcrumbList",
  "itemListElement": [
    { "@type": "ListItem", "position": 1, "name": "Home", "item": "https://virtualeconomyindex.com/" },
    { "@type": "ListItem", "position": 2, "name": "Counter-Strike 2", "item": "https://virtualeconomyindex.com/cs2/" },
    { "@type": "ListItem", "position": 3, "name": "Rifles", "item": "https://virtualeconomyindex.com/cs2/rifles/" },
    { "@type": "ListItem", "position": 4, "name": "AK-47", "item": "https://virtualeconomyindex.com/cs2/rifles/ak-47/" },
    { "@type": "ListItem", "position": 5, "name": "AK-47 | Redline" }
  ]
}
```

### 5.7 Site-wide blocks (home page only)

```json
{
  "@context": "https://schema.org",
  "@graph": [
    {
      "@type": "Organization",
      "@id": "https://virtualeconomyindex.com/#organization",
      "name": "Virtual Economy Index",
      "url": "https://virtualeconomyindex.com/",
      "logo": "https://virtualeconomyindex.com/images/logo-512.png",
      "description": "Neutral index of virtual economies: prices, price history, marketplace comparison and named indexes for virtual items and game currencies.",
      "sameAs": ["{each official social profile URL}"],
      "contactPoint": {
        "@type": "ContactPoint",
        "contactType": "press",
        "url": "https://virtualeconomyindex.com/press/"
      }
    },
    {
      "@type": "WebSite",
      "@id": "https://virtualeconomyindex.com/#website",
      "name": "Virtual Economy Index",
      "alternateName": "VEI",
      "url": "https://virtualeconomyindex.com/",
      "publisher": { "@id": "https://virtualeconomyindex.com/#organization" }
    }
  ]
}
```

### 5.8 Retired rich results: do not attempt

- `FAQPage`: rich result retired on 7 May 2026. No `FAQPage` markup anywhere (SEO-4). Visible question-and-answer text is still welcome.
- `HowTo`: retired in 2023.
- Sitelinks search box (`SearchAction` on `WebSite`): retired in November 2024. Do not emit `potentialAction`.
- Retired in June 2025 (Verify the exact list): book actions, course information, claim review, estimated salary, learning video, special announcement, vehicle listing. Practice problems were retired in late 2025 (Verify).
- Price-drop annotations require a single `Offer`, not `AggregateOffer`; do not restructure markup to chase them.

Rich results are never guaranteed, and new domains often wait months for them. Every release validates one page per template in Google's Rich Results Test and the Schema.org validator.

---

## 6. Internal linking model

### 6.1 Hierarchy

Home → game hub → category list → weapon list → item → variant. Beside it: game hub → cases list → case → items; game hub → collections list → collection → items. Site-level hubs are `/indexes/`, `/marketplaces/`, `/learn/`, `/glossary/`, `/methodology/` and `/statistics/`. Every indexable page is at most 3 clicks from the home page and has at least 5 inbound internal links from indexable pages (Verify: heuristic).

### 6.2 Link modules per page type

All modules are server-rendered. Counts are maximums; a module with fewer than 2 candidates is omitted.

| Page type | Modules |
|---|---|
| Home | All game hubs; 3 launch indexes; 10 top movers; 10 top items by volume; 5 newest release pages; 6 tools; 3 newest articles |
| Game hub | Every category list; cases and collections lists; 20 top items by volume; 10 gainers and 10 losers; 10 newest items; all tools; game indexes; 5 newest release pages; link to the HTML sitemap |
| List | All children across paginated pages of 50; sibling lists (all weapons in the category); parent; 3 relevant tools |
| Item | All variants; 8 related items from the same collection; 6 from the same weapon; 6 in the same price band; 4 biggest movers in the category; every parent case (up to 3); the parent collection; 3 tools pre-filled with the item; up to 3 articles; up to 5 glossary terms; each index the item belongs to |
| Variant | Parent item; all sibling variants; 4 same-variant items from the same collection |
| Case | Every contained item; parent collection; 6 related cases (nearest release dates); case return calculator pre-filled; the case index; the release page |
| Collection | Every item; parent cases; 6 sibling collections |
| Marketplace | All comparison pages that include it; 10 items where it is cheapest; fee methodology |
| Comparison | Both profiles; 4 other comparisons that share a marketplace |
| Index | Every constituent; methodology page; statistics page; other indexes |
| Release | Every new item; the new case or collection; game hub; previous and next release pages |
| Article | At least 5 item or hub links in the body; 3 related articles; author page |
| Glossary | 3 related terms; 2 pages where the term is applied (a tool or a methodology page) |

An item page carries 20 to 40 links in its content modules, not counting variants, breadcrumbs and navigation.

### 6.3 Breadcrumbs

Every page except the home page shows a breadcrumb that mirrors the URL hierarchy and matches the `BreadcrumbList` exactly. An item's breadcrumb goes through its category and weapon lists (Home › Counter-Strike 2 › Rifles › AK-47 › item name), not through `/items/`. The last crumb is plain text. An item in several cases has one fixed breadcrumb; cases appear in the "Contained in" module.

### 6.4 Anchor text

- The anchor of a link to an item is the item name; to a hub, the hub name ("AK-47 skins"); to a tool, the tool name. Never "view", "click here", "more" or a bare price.
- An image link has alt text equal to the name.
- The same destination gets the same anchor everywhere, except that variant links may use the variant name alone inside the item's own variants table.
- Affiliate links to marketplaces carry `rel="sponsored nofollow"`. Links inside embeddable widgets use the brand name or item name only (section 9).
- The first use of a glossary term in hand-written content and in fixed template text is linked automatically, at most once per term and 5 per page.

### 6.5 HTML sitemap pages

`/cs2/all-items/` (section 5 of the decisions file) lists every served item with its picture and price, the most valuable first (`?sort=price-low` and `?sort=name` change the order; `type`, `from`, `below` and `week` narrow it down and are `noindex`), 500 links per page, self-canonical per page, linked from the game hub and footer. One such page set exists per game. It guarantees a crawl path independent of the modules.

### 6.6 New pages and orphan detection

- When a cohort opens, each new page must already be linked from at least one hub that is itself indexed: its list page, its collection or case page, and the HTML sitemap. SEO-2 names only the data rule and an open cohort, so no cohort waits for the crawl that counts the links (`IndexationGate:FirstInboundLinkCohort` 1000); pages with fewer than 5 inbound links from the nightly report below get more links instead of being held back.
- The "new" modules on the home page and game hub show the newest `Indexable` pages for 14 days.
- A nightly worker job builds the internal link graph from rendered pages and reports: indexable pages with fewer than 5 inbound links; indexable pages more than 3 clicks from home; links to `Hidden` pages, redirects or 404 responses; sitemap URLs that are not linked. Each count must be zero; a non-zero count fails the weekly check in section 2.5.

---

## 7. Content programme for search

### 7.1 Roles

| Content | Role | Rule |
|---|---|---|
| Articles `/learn/` | Support the price, tool and index pages and earn links; not the traffic plan (SEO-7) | 800 to 1,500 words (guides 1,500 to 3,000; product specification section 9.2); at least one first-hand chart or table from our data; at least 5 links to item or hub pages |
| Glossary | Be cited for definitions; internal link targets | 100 terms by month 8; 150 to 350 words each; the definition in the first sentence |
| Methodology | Trust, and the source journalists and assistants cite (DATA-3) | One page per derived metric and per index; formula, inputs, worked example, change log |
| Statistics | Citation-ready figures | Dated figures, each with a sentence that can be quoted alone; charts free to reuse with attribution; CSV download; updated monthly |
| Marketplace profiles and comparisons | Neutral facts sellers cannot publish | Data-led; hand-written verdict of at most 120 words |
| Original studies (published under `/learn/`) | Links and press | One per month from month 4, timed to an event |

### 7.2 Release-page procedure

Prepared in advance:

1. A release template under `/cs2/updates/` with empty modules: summary, new items table, case or collection block, "what changed".
2. A worker job that detects new items in the catalogue source and raises an alert to the owner.
3. A draft generator that fills the template from catalogue data.

On release day, target publication within 3 hours of detection:

1. The catalogue job imports the new case, collection and items, and creates their pages as `NoIndex`.
2. The draft release page is generated. A human or senior-model reviewer checks names, counts and the release date, and writes a 100 to 200 word summary.
3. Publish. The release page is `Indexable` at once. New case and item pages become `Indexable` under the release exception in section 2.4 as soon as each passes its data-quality rule in the product specification with the history requirement replaced by "all history since release".
4. Add the release to the home and game hub "new" modules. Regenerate the `cs2-updates` sitemap. Send IndexNow. Request indexing of the release page and the case page by hand in Search Console.
5. Post through the distribution channels in the growth plan.
6. Update the summary at 24 hours and at 7 days with first price data ("the case opened at $X and is $Y after one week"). After 30 days the normal data-quality rule applies.

### 7.3 Comparison pages

Only marketplace against marketplace, only for pairs with evidence of demand, in alphabetical order (`/marketplaces/{a}-vs-{b}/`). Start with 10 pairs among the 5 largest marketplaces by visits; add a pair only when the keyword export or Search Console shows queries for it. Never generate item-against-item pairs or every marketplace pair.

### 7.4 Twelve-month editorial calendar

Counts are new pages published in the month. Release pages depend on the game's schedule: the figures are an assumption (Verify).

| Month | Articles | Glossary | Methodology | Statistics | Marketplace profiles | Comparisons | Studies | Release pages |
|---|---|---|---|---|---|---|---|---|
| 1 | 4 | 20 | 4 | 0 | 0 | 0 | 0 | as they occur |
| 2 | 6 | 20 | 4 | 1 | 8 | 0 | 0 | 1 |
| 3 | 4 | 15 | 2 | 1 | 7 | 4 | 0 | 1 |
| 4 | 4 | 15 | 1 | 1 | 0 | 3 | 1 | 1 |
| 5 | 4 | 10 | 1 | 0 | 0 | 3 | 1 | 1 |
| 6 | 4 | 10 | 1 | 1 | 0 | 0 | 1 | 1 |
| 7 | 4 | 5 | 2 | 1 | 3 | 0 | 1 | 2 |
| 8 | 4 | 5 | 2 | 1 | 3 | 2 | 1 | 2 |
| 9 | 4 | 10 | 2 | 1 | 2 | 2 | 1 | 2 |
| 10 | 3 | 10 | 1 | 1 | 0 | 0 | 1 | 2 |
| 11 | 3 | 5 | 1 | 0 | 0 | 0 | 1 | 2 |
| 12 | 3 | 5 | 1 | 1 | 0 | 0 | 2 | 2 |
| Total | 47 | 130 | 22 | 9 | 23 | 14 | 10 | about 17 |

Months 7 to 9 include the glossary, methodology and marketplace pages for the vertical chosen at gate B (scaled in phase 4); the second-vertical pilot in phase 1 needs only its hub, methodology and data-source pages. Month 12 includes the annual report as the second study.

### 7.5 Article topic rule

A topic is accepted only if it does one of these: explains a number the site computes; supports a tool; reports an original finding from the site's data; or documents a release. "Best skins" lists are allowed only when ranked by a stated metric from our data and dated.

### 7.6 Using drafted text from artificial intelligence safely

1. Every hand-written page type (article, glossary, methodology, statistics, release summary, marketplace verdict) may be drafted by a model, and must be reviewed before publication by the owner or by a senior model in a separate review pass with the source data attached. The reviewer's name and the review date are stored in the Markdown front matter. A page without them does not build.
2. Every article contains first-hand data: at least one chart or table generated from the site's database, with the query date.
3. Every number in the text is checked against the database at review; numbers are written with their date.
4. Every article names an author with a page under `/authors/{name}/` that states who the person is, their role and how the site's data is produced. Model-drafted, human-reviewed pieces say so on the author page.
5. At most 6 articles per month (the calendar's ceiling). No bulk generation of articles for query variations.
6. No generated prose on programmatic pages beyond the data-summary sentences of section 3.4.
7. Translations are reviewed by a fluent human before publication.

---

## 8. Search in artificial intelligence assistants

Google states that its artificial intelligence features use the normal index and ranking systems; a page must be indexed and snippet-eligible to appear (source: Google's 2026 guide). Referrals from assistants to comparable sites are tiny: ChatGPT sent 0.06 to 0.16 percent of visits (source: Semrush). No build time is allocated beyond the following.

Do:

1. Put the answer in the first 100 words as plain text with a number and a date, for example "As of 14 March 2027 the cross-market price of the AK-47 | Redline is $11.42." (Verify: heuristic.)
2. Keep all content in server-rendered HTML.
3. Allow retrieval crawlers (SEO-6) and get indexed in Bing, which feeds Copilot and is a source for ChatGPT search; IndexNow (section 4.8) covers this without a Bing account.
4. Publish methodology and statistics pages; they are what gets cited.
5. Give every index a "Cite this index" block with a ready sentence and URL.
6. Track citations in the Search Console report for artificial intelligence features (Verify that it exists as described; the Bing Webmaster Tools report is added only if Bing Webmaster Tools is set up later, HOST-7) and crawler hits in the logs.

Do not:

1. Do not create `llms.txt` (SEO-6); 97 percent of such files received zero requests (source: Ahrefs, May 2026).
2. Do not add special markup, chunk content, or rewrite pages "for assistants".
3. Do not generate pages for prompt variations or question lists.
4. Do not seek inauthentic mentions on forums; Google treats this as spam.
5. Do not block snippets, and do not hide data behind scripts.
6. Do not build comparison and definition pages expecting clicks; they are for citations and links.

---

## 9. Link earning tied to product

Ordered by expected return (Verify: research judgement made before the evidence review; grade C at best). No systematic study of links by content format was found. Estimated chance that one tool earns 50 or more referring domains in its first 12 months: 30 to 50 percent. Evidence that an index earns press citations is weak (estimated 30 to 50 percent chance of one citation in a recognised outlet within 18 months, POS-3), and the index position is not unowned: Pricempire and CSMarketCap already publish single-game indexes, the second with a written method. Our indexes differ by open methodology, free data under an open licence (PROD-6) and, later, the cross-game composite. They are built because they are cheap once prices exist, not as the growth plan.

| Asset | What earns the link | Rule |
|---|---|---|
| Named indexes (POS-3) | A daily number with a name, an open method and a fixed revision policy | Methodology page; "Cite this index" block; daily-close history download as CSV, free with attribution (PROD-6) |
| Statistics pages | Dated, quotable figures | Reuse licence stated on the page: free with a link |
| Free tools | Usefulness without sign-in | Shareable result URLs that canonicalise to the tool |
| Embeddable widgets (phase 3) | Price chart, price badge, index ticker | A visible attribution link to the matching item or index page; the anchor is the brand name or item name; the link is not hidden, not styled away, and never carries keyword anchors (optimised widget anchors breach Google's link spam policy). Embed URLs are blocked from crawling. |
| Free API tier (phase 3) | Developers link to the documentation | Attribution required by the terms: "Data: Virtual Economy Index" with a link |
| Original studies | News value | Monthly; sent to gaming and esports press with one chart and one sentence |
| Community distribution | Brand searches and direct visits | Mostly `nofollow` links; counted for brand search, not for referring domains |

Never buy links, exchange links, or run guest-post campaigns.

Targets for referring domains (estimates; for reference tradeupspy.com has about 2,200 and pricempire.com about 7,300, and the median young domain that ranks in a top ten has 45). The earlier targets (50, 250 and 700) were set against the withdrawn forecast; the first two rows below are the whole-site pass thresholds of gate B (VAL-E02 in `docs/14-assumptions-evidence-and-validation.md`), and the last two are the earlier targets scaled by the ratio of the EVD-1 median to the earlier base forecast. Review them monthly against the forecast:

| When | Referring domains (estimate) |
|---|---|
| 90 days after cohort 1 (about month 5) | 20 |
| 180 days after cohort 1 (about month 8) | 40 |
| Month 12 | 80 |
| Month 18 | 160 |

Measure with the Search Console Links report and, if the optional keyword purchase is made (section 10.4), the tool's backlink export in that month.

---

## 10. Measurement

### 10.1 Day-one setup

Measurement at launch uses Google Search Console alone plus data the site collects itself (HOST-7, MIN-5). Every procedure in this section works with the Search Console interface and its export.

| Tool | Setup | Note |
|---|---|---|
| Google Search Console | Domain property verified by DNS; sitemap index submitted | HOST-7; the only outside account at launch |
| First-party page-view counter | The server adds one to a counter per path and day in the database; no cookie, no third-party script | HOST-7; the source of total visits |
| Crawler hit recording | Inside the application (decision SEO-8): simply.com gives the owner the IIS access logs only in its control panel, so the application cannot read them (verified 2026-12-19). A request whose user agent names a crawler of `CrawlerLogs:Crawlers` is verified off the request path (reverse DNS or published address ranges) and added to a daily table by crawler, page type, status and response time | Covers Googlebot, Bingbot and every crawler named in robots.txt |
| Chrome User Experience Report and PageSpeed Insights API | Weekly pull for one URL per template | Free |
| Update annotations | A table of Google update dates maintained by hand | Used on every chart |

Not set up at launch; optional upgrades when a measured need appears (MIN-6, HOST-7): the Search Console bulk export to BigQuery (it is not backfilled, so it only adds data from the day it is switched on; until then the interface keeps 16 months), Bing Webmaster Tools (imported from Search Console; Bing already receives URLs through IndexNow), and any third-party analytics script.

Google Analytics loads only after the visitor accepts (HOST-7), so it counts fewer visits than the first-party counter.

### 10.2 Weekly dashboard

| Indicator | Source | Threshold |
|---|---|---|
| Indexed share per cohort file | Search Console | 70 percent or more to advance; below 40 percent at four weeks is a stall |
| "Crawled - currently not indexed" share | Search Console | 20 percent or less; above 30 percent is a stall |
| "Discovered - currently not indexed" count | Search Console | Falling |
| Googlebot requests per day; share with status 200, 304, 404, 5xx | Logs | 5xx and 429 below 0.5 percent; unexplained 404 below 2 percent |
| Median origin response time to Googlebot | Logs | Below 200 milliseconds |
| Share of indexable URLs crawled in the last 30 days | Logs | 80 percent or more (Verify) |
| Non-brand clicks and impressions | Search Console Performance report with a query filter that excludes the brand terms (interface or its export) | Rising on a four-week average |
| Pages with at least one click | Search Console Performance report, Pages tab (export; the interface lists at most 1,000 rows, so read it per page type with a URL filter) | Rising |
| Queries in positions 1 to 3, 4 to 10, 11 to 20 | Search Console Performance report, Queries tab (export) | Rising |
| Brand impressions | Search Console branded filter (Verify) | Rising |
| Click-through rate at positions 1 to 5 by template and by device (desktop, mobile) | Search Console Performance report filtered by the template's URL pattern and by device (export) | A template below half the site median gets a title and description review. Compared with the table in section 1.1; feeds gate B |
| Core Web Vitals pass rate by template | Search Console, Chrome User Experience Report | 100 percent of templates "Good" |
| Referring domains | Search Console Links | Against section 9 |
| Citations and crawler hits from assistants | Search Console, logs | Recorded; no threshold in year one |
| Returning-visitor share; tool completions | First-party page-view counter and own events (HOST-7) | Recorded; owned by the retention plan |
| Orphan and broken-link counts | Nightly job (section 6.6) | Zero |

### 10.3 Monthly review checklist

- [ ] Compare organic and total visits with the forecast in section 1.3 and record where they fall against the 10th percentile, median and 90th percentile.
- [ ] Run the pruning rules (section 2.7).
- [ ] Review the 50 pages with the most impressions and a click-through rate under 1 percent; rewrite title patterns if a template is the cause.
- [ ] Review queries at positions 8 to 20 with over 100 impressions; add the pages to hub modules.
- [ ] Review queries with impressions but no dedicated page; propose at most 5 new pages.
- [ ] Check the Search Console reports for manual actions, security issues and structured data errors: all must be empty.
- [ ] Within 7 days after a Google update ends, compare each template's clicks for the 14 days before and after.
- [ ] Re-validate one page per template in the Rich Results Test.
- [ ] Check the editorial calendar against delivery.
- [ ] Re-read robots.txt and confirm the crawler tokens are still current.

### 10.4 One-time keyword research purchase

This purchase is the optional checkpoint A (EVD-4): if the owner chooses to make it, they buy one month of Ahrefs or Semrush (about 130 to 140 United States dollars: Verify the price) once the site is live, and the traffic model is re-run with the result. It is not needed before launch and blocks nothing; without it, cohorts are ordered by the demand score of section 2.4. The outcome is a confirmed or changed order of page types and of verticals. Budget one day. The full export list is in `docs/research/09-evidence-demand-and-traffic-model.md` section 7 and the validation document; it includes the items below:

1. Volume, difficulty and current ranking URLs for the 13 head terms the research could not obtain (research report section 6.3).
2. All ranking keywords of pricempire.com, csgoskins.gg, csfloat.com, cs.money, skinport.com, tradeupspy.com and csgodatabase.com, with volume and position.
3. Volume for every item, case and collection name in the catalogue, with and without "price" (bulk keyword check).
4. Volume for variant phrases of the top 500 items (exterior and StatTrak names).
5. "{a} vs {b}" volumes for all marketplace pairs.
6. The backlink profiles of tradeupspy.com and pricempire.com: which pages earn their links.
7. A result-page audit of about 200 item queries and 50 queries each for tools, indexes and glossary terms: whether an artificial intelligence overview appears, and whether a non-marketplace site with authority score 40 or less holds a position from 3 to 10. This is the cheapest way to reduce the largest uncertainty, the share of demand a new domain can rank for.
8. The top organic keywords of the incumbents in the candidate second verticals (trading cards and Old School RuneScape first), so that the pilot of POS-6 is chosen on measured demand.

Decision rule from the demand review: if the measured global volume of the item class is under 0.8 million searches a month, or sites under two years old hold under 2 percent of top-ten places on the sampled terms, the low column of section 1.3 becomes the planning case and Counter-Strike 2 search alone does not justify the build.

How the export changes the plan: it is loaded into a keyword table keyed by item. The demand score becomes `0.6 × percentile of search volume + 0.4 × the proxy score` for items with a volume figure, and the proxy alone otherwise. Cohort 1 and every later cohort are ordered by the new score. Variant pages qualify when the variant phrase has 50 or more monthly searches. Comparison pairs and article topics are re-ranked by volume. Title patterns are checked against the dominant phrasing ("price" against "value" against "worth").

---

## 11. Checklists

### 11.1 Launch checklist

Phase 0, "Live" (week 1). This is all that launch needs; the owner's part is under one hour (MIN-5, `docs/13-owner-checklist.md`):

- [ ] The domain answers over TLS (IIS on simply.com with the control panel's Let's Encrypt certificate, HOST-2); `www` and HTTP redirect with one 301 (rewrite rules in `web.config`, HOST-4).
- [ ] Trailing-slash and lowercase normalisation tested; one hop only.
- [ ] `robots.txt` matches section 4.5.
- [ ] `/sitemap.xml` lists only existing files; every listed URL returns 200, is `Indexable` and is self-canonical.
- [ ] Search Console domain property verified; sitemap submitted.
- [ ] First pages published: home (static version), the Steam Market fee calculator, a first set of Counter-Strike 2 item pages under their index state (SEO-2), about, contact, legal pages and the methodology hub.
- [ ] Unknown URL returns 404 with status 404.
- [ ] No public response sets a cookie.

Phase 1, before cohort 1 opens (none of these delays phase 0):

- [ ] Redirect table exists and is consulted before a 404 is returned.
- [ ] IndexNow key file is reachable; a test submission returns 200 or 202.
- [ ] The first-party page-view counter and the crawler table are filling.
- [ ] Output cache active: a second request to a public page is served from the output cache with or without a session.
- [ ] Conditional requests return 304.
- [ ] Maintenance mode returns 503 with `Retry-After`.
- [ ] `Organization` and `WebSite` blocks on the home page validate.
- [ ] Every template passes its definition of done (11.2) and the Rich Results Test.
- [ ] Script and CSS budgets enforced in the build; laboratory largest contentful paint under 1.8 seconds on each template.
- [ ] Orphan report is zero for cohort 0.
- [ ] Cohort 0 pages published: home, game hub, tools, about, contact, legal pages (the press page follows in phase 2), at least 4 articles, 20 glossary terms and 4 methodology pages.
- [ ] Cohort 1 membership list generated, reviewed by the owner and stored.
- [ ] The 10-case `Product` test batch is selected and recorded.
- [ ] Indexation log file created with its first row.

Not part of launch (MIN-1, MIN-6): Cloudflare, a staging host, an `api` subdomain, Bing Webmaster Tools, the BigQuery export and third-party analytics.

### 11.2 Definition of done per page type

Common to every page type:

- [ ] Complete and usable without JavaScript; all content in the first HTML response.
- [ ] Title follows its pattern and is 30 to 60 characters; a unit test covers the longest name in the catalogue.
- [ ] Meta description follows its pattern and is 120 to 155 characters.
- [ ] Exactly one H1; H2 sections in the specified order; no skipped heading levels.
- [ ] Self-referencing absolute canonical; parameter URLs canonicalise per section 3.6.
- [ ] Robots meta matches the page's index state; `Hidden` returns 404.
- [ ] Breadcrumb visible and equal to the `BreadcrumbList`.
- [ ] JSON-LD matches section 5 and validates; every marked-up value is visible on the page.
- [ ] Open Graph and social card fields present.
- [ ] Visible "Daily data updated" time equals `lastmod`, `dateModified` and `Last-Modified`.
- [ ] `Cache-Control`, `ETag` and 304 behaviour per section 4.9.
- [ ] Every image has `width`, `height` and alt text per section 3.5.
- [ ] Enabled advertising slots have reserved heights and disabled slots take no space (MON-7); layout shift under 0.05 in the end-to-end test.
- [ ] Registers its sitemap section through the interface; only `Indexable` pages are listed.
- [ ] Interface text comes from resource files (TECH-12).

Item and variant pages:

- [ ] Above the fold: cross-market price, 7-day and 30-day change, cheapest marketplace, spread, sparkline.
- [ ] Marketplace table shows source and observed time per row (DATA-3); affiliate links labelled with `rel="sponsored nofollow"`; ordering by price.
- [ ] History table of 7, 30, 90 and 365-day values in HTML beside the chart.
- [ ] Data summary has 3 to 6 sentences from the template families; the variation test passes.
- [ ] Item page: no `Product` markup. Variant page: `Product` with `AggregateOffer` for that one variant in United States dollars, only when the variant is in the test batch or the roll-out is recorded (section 5.3); no ratings.
- [ ] All link modules of section 6.2 present; 20 to 40 content links.
- [ ] Variant page: `noindex, follow` and absent from sitemaps until released; self-canonical.
- [ ] Delisted item still returns 200 with a status badge.

Case and collection pages:

- [ ] Above the fold: price, expected value against price, drop status, 30-day change (case); count, median price, group change (collection).
- [ ] Full contents table with a link to every item.
- [ ] Data summary from the case template families.
- [ ] `Product` markup only when the case is in the test batch or the roll-out is recorded; no odds or return figures in the markup.

List, movers and HTML sitemap pages:

- [ ] 50 rows per page (500 links on HTML sitemap pages); plain pagination links; page 2 and later self-canonical with ` - Page {n}` in the title.
- [ ] `?page=1` redirects; an out-of-range page and an empty filter result return 404.
- [ ] Sort and filter controls do not create crawlable links.
- [ ] `ItemList` markup for the rows shown.

Index and statistics pages:

- [ ] Daily close with its date, the changes and the chart above the fold.
- [ ] Constituents table with weights and links.
- [ ] Link to the methodology page; "Cite this index" block.
- [ ] `Dataset` markup; `distribution` only when the download exists.

Marketplace and comparison pages:

- [ ] Fee schedule with source link and verification date.
- [ ] Price level computed against the cross-market median, with the number of items compared.
- [ ] Comparison URL in alphabetical order; the reverse order redirects with 301.

Tool pages:

- [ ] Calculator works without sign-in; a server-rendered worked example is present in the HTML.
- [ ] No advertising above the calculator on mobile.
- [ ] Result URLs with parameters canonicalise to the bare tool URL.
- [ ] No `SoftwareApplication` markup.

Articles, glossary, methodology and release pages:

- [ ] Front matter has author, reviewer, review date, published and modified dates.
- [ ] `Article` (or `DefinedTerm`) markup with `datePublished`, `dateModified`, `author`.
- [ ] At least one first-hand chart or table (articles); definition in the first sentence (glossary); formula and worked example (methodology).
- [ ] At least 5 links to item or hub pages (articles); author page exists.
- [ ] Release pages: `NewsArticle` is not used; `Editorial` cache policy with an output-cache eviction on every content change; updates at 24 hours and 7 days scheduled.
