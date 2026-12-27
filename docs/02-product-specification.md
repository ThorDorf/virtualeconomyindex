# Product specification

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

Date: 2026-12-16. Status: proposed. This document agrees with `docs/01-decisions.md`; identifiers such as SEO-2 refer to that file, and that file wins on any conflict. Visual styling and component internals are in `docs/09-interface-design-system.md`; this document names components in plain words (for example "marketplace comparison table") and fixes what they contain.

Every page type, tool and feature carries a phase tag (0 to 5) from section 10 of the decisions file. "Verify" marks a fact that research did not confirm; the first task that depends on it confirms it and uses the stated fallback until then.

**Revision note (2026-12-16).** This document was revised after the evidence review (`docs/research/08-evidence-search.md`, `docs/research/09-evidence-demand-and-traffic-model.md`, `docs/research/10-evidence-product-and-revenue.md`; decisions EVD-1 to EVD-7). The assumption register and the validation experiments are in `docs/14-assumptions-evidence-and-validation.md`. Any figure marked "estimate" is a planning assumption, not a measurement. A feature marked "conditional" keeps its full specification here but is built only after its demand test has passed (EVD-3, gate C in EVD-6).

## 1. Product summary

virtualeconomyindex.com is the neutral index of virtual economies (POS-1). It sells no items and owns no marketplace (POS-2). The launch vertical is Counter-Strike 2 (POS-6). Because that market is small, shrinking and contested, a second vertical is piloted with 300 to 500 pages before the end of Phase 1: trading cards (Magic through Scryfall, subject to its terms), with Old School RuneScape as the fallback. The order of expansion after the pilot is decided by measured results at gate B (EVD-5), not fixed here.

### 1.1 Personas

| Persona | Who | Searches for | Returns because of |
|---|---|---|---|
| Kasper, the price checker | Casual player who received a drop or wants one skin | "ak-47 redline price", "kilowatt case price" | Watchlist, one price alert |
| Marta, the trader | Buys and sells weekly across marketplaces | "csfloat vs skinport fees", "steam market fee calculator", "trade up calculator" | Spread and fee tools, alerts, movers |
| Jonas, the collector and investor | Holds an inventory worth 500 to 20,000 dollars, stores cases | "cs2 case prices", "cs2 inventory value", "cs2 market cap" | Daily portfolio valuation, indexes, weekly email |
| Leo, the case opener | Wonders whether opening is worth it | "is fever case worth opening", "case odds cs2" | Case expected value pages, release pages |
| Priya, the writer and developer | Journalist, creator, analyst or developer who needs a citable number | "cs2 market size", "cs2 skin market crash" | Named indexes, statistics pages, press page, later the API |

### 1.2 Product pillars

| Pillar | Content | Phase |
|---|---|---|
| Price pages | Item, variant, case, collection, list, movers and release pages with cross-marketplace comparison and history (SEO-1) | 1 |
| Indexes | "VEI CS2 100", "VEI CS2 Case Index", "CS2 listed market capitalisation" with a daily close (POS-3). Pricempire and CSMarketCap already publish single-game indexes, so ours differ by open methodology and by free data under an open licence (PROD-6); they are built because they are cheap once prices exist, not as the growth plan | 1 |
| Tools | Six calculators that work without JavaScript (TECH-2) | 0 to 2 |
| Retention features | Accounts, watchlist, alerts, portfolio, weekly email, daily movers (POS-4). Built in the order the demand tests justify; see the build order in section 6 | 2, conditional (EVD-3, gate C) |
| Content | Articles, glossary, methodology, marketplace profiles, statistics pages | 0 to 2 |
| Data products | Subscriptions at tested prices (MON-2), CSV export of item history and portfolios, public API, embeds (DATA-5). Index daily closes as CSV and embeds are free with attribution (PROD-6) | 3 |

## 2. Rules shared by every page

### 2.1 Vocabulary

An **item** is one skin or other object, for example "AK-47 | Redline". A **variant** is one tradable form of an item with its own market name: exterior (Factory New, Minimal Wear, Field-Tested, Well-Worn, Battle-Scarred) combined with normal, StatTrak or Souvenir. Items without exteriors (cases, stickers, agents, charms) have exactly one variant. The **default variant** of an item is the normal (not StatTrak, not Souvenir) variant with the highest liquidity score; ties go to Field-Tested, then Minimal Wear, Factory New, Well-Worn, Battle-Scarred. Item pages show the default variant's numbers.

### 2.2 Formats

| Kind | Format |
|---|---|
| Money | United States dollars in HTML (URL-3). `$0.03`, `$31.20`, `$1,234.56`; two decimals below 10,000 dollars, none from 10,000. Statistic tiles abbreviate from one million (`$3.42M`, `$4.21B`) with the full value in the `title` attribute. The currency selector converts on the client only. |
| Percent change | One decimal, sign and arrow: `▲ +4.1%`, `▼ −2.3%`, `0.0%`. Above 999.9 show `>+999%`. Never colour alone. Full formatting rules are in `docs/09-interface-design-system.md` section 5, which wins on any detail not fixed here. |
| Counts | Thousands separators: `12,480`. |
| Index value | Two decimals: `1,042.37`. |
| Float | Two decimals for range bounds (`0.07`), four for calculated floats (`0.0960`). |
| Time | `<time datetime>` in Coordinated Universal Time with relative text: "just now" (under 1 minute), "4 minutes ago", "3 hours ago", "5 days ago", then a date `16 Dec 2026` from 7 days (TECH-14: no abbreviated units). All daily boundaries in this document are 00:00 Coordinated Universal Time. |
| Missing value | `—` with the `title` "No data". |

### 2.3 Freshness and stale data

Each marketplace price has a "last confirmed" time: the last successful poll that saw it, not the last change (DATA-2 stores changes only).

| State | Rule | Behaviour |
|---|---|---|
| Current | Confirmed within 6 hours | Shown normally; counts toward metrics and gates |
| Stale | Confirmed 6 to 72 hours ago | Row greyed with a "stale" label; excluded from every derived metric |
| Expired | Older than 72 hours | Row not shown |

When a page has no current price: the headline shows the last daily close labelled "Last known price, {date}", change badges show `—`, the primary call to action becomes "Set an alert" (or "View price history" before Phase 2), `Product` structured data is omitted, and the page state falls to `NoIndex` after 14 consecutive days without a current price. The page is never removed (URL-5). Thresholds live in configuration (TECH-13).

### 2.4 Empty states

Every empty section explains why and offers one next step. Tables with no rows show one sentence and a link to the parent list. A list page whose filter combination has no results returns status 404 (URL-4). Sections whose data is entirely missing (for example "Found in" when the source is unknown) are omitted rather than shown empty.

### 2.5 Advertising slots

MON-4 and MON-7 apply: every template includes the slot partial from the first release, but a slot is rendered only when it is enabled in configuration for that page type. A disabled slot takes no space; an enabled slot always reserves its fixed height and shows a house promotion when no network fills it. No slot is enabled before Phase 3. Public HTML is the same for every visitor (HOST-2), so for Plus and Pro the slots are removed on the client (`docs/06-architecture.md` section 3.6). Slot names, sizes and positions are fixed in `docs/09-interface-design-system.md` section 3.5; which slots each page type carries is fixed in `docs/05-monetisation-plan.md` section 3.3, which wins over the per-page "Advertising" lines in section 3 where they differ.

| Slot | Name in the design system | Position |
|---|---|---|
| A1 | `leaderboard` | Leaderboard under the header |
| A2 | `rail` | Sticky right rail, desktop only |
| A3 | `in-content` | In-content, between two named sections; at most three per page |
| A4 | `anchor` | Mobile bottom anchor |
| A5 | `after-content` | After the main content |

Never inside tables, between an H1 and its price, above a calculator on mobile, or on account, pricing, legal, sign-in or checkout pages.

### 2.6 Elements on every public page

Global header (logo, game switcher, navigation: Items, Cases, Marketplaces, Indexes, Tools, Learn; search; currency; theme; account), breadcrumb with `BreadcrumbList` structured data (all pages except home), a "How we calculate this" link beside every derived number pointing to its methodology page (DATA-3), source marketplace and observed time on every price, and the footer (link columns, data sources, operator details, the statement that the site is not affiliated with Valve). Titles stay within 60 characters and meta descriptions within 155; when a pattern overflows, drop its last clause.

### 2.7 Indexation

Programmatic pages follow SEO-2: `Hidden`, `NoIndex` or `Indexable`, and become `Indexable` only when they pass the data-quality rule in their catalogue entry and their cohort is open. "Days of history" means a daily reference close exists for at least that many of the most recent days, with at most 2 gaps. A daily reference close of either basis counts: our own archive (`Archive`) or a backcast from backfilled source history (`Backcast`, decision DATA-10); a source's published window statistics covering at least that many days also count (PROD-5). Hand-written pages (articles, glossary, methodology, tools, hubs, static pages) form the ungated cohort 0 and are indexable when their front matter says `status: published`. Release exception (SEO-2): the pages for a newly released case or collection and its items, up to 60 pages per release, skip the cohort queue, and for their first 30 days "days of history" is replaced by "all history since release" (`docs/03-search-engine-optimisation-playbook.md` section 2.4).

**Single-exchange games (second-vertical pilot, POS-6).** The rule of PROD-5 that an item or variant page needs at least 3 marketplaces with a current price cannot apply to a game whose items trade on one official exchange (for example the Grand Exchange of Old School RuneScape). For those games the eligibility rule is: at least 30 days of history and a current price from the one official source. Every gate in section 3 that says "at least 3 marketplaces with a current price" is read this way for such a game; all other parts of each gate (image, known category, liquidity where defined) still apply, and SEO-1 is met by history, liquidity and index membership instead of cross-marketplace comparison. Two points are not settled by the decisions file and must be raised by the pilot task before any pilot page is released: whether trading-card pages built on Scryfall, one source that relays prices from more than one marketplace, fall under this rule or under PROD-5; and what "current" means for a source that publishes once a day, because the 6-hour limit of section 2.3 cannot be met by a daily file (`docs/08-data-sources-and-compliance.md` section 4).

## 3. Page type catalogue

Each entry lists: purpose and target queries; sections top to bottom; title, meta description and H1 patterns; links out; primary call to action; data-quality rule; advertising slots; phase. Shared rules from section 2 apply and are not repeated. Where a title, meta description or H1 pattern below differs from `docs/03-search-engine-optimisation-playbook.md` section 3.2, the playbook wins.

### 3.1 Home `/` (Phase 0 static version, Phase 1 full)

- **Purpose:** explain the site and route visitors. Queries: brand, "virtual economy index".
- **Sections:** (1) global statistics bar: Counter-Strike 2 market capitalisation, 24 hour volume, VEI CS2 100 value and 24 hour change, items tracked, marketplaces tracked; (2) H1 and one-sentence description; (3) index chart of VEI CS2 100, 90 days; (4) movers: top 5 gainers and top 5 losers, 24 hours; (5) games row (Counter-Strike 2; later games as "coming" text without links); (6) top items table, 50 rows by market capitalisation: rank, image, name, reference price, 24 hour, 7 day, 30 day change, volume, market capitalisation, 7 day sparkline; (7) tools strip, 6 links; (8) latest 3 articles. Phase 0 shows sections 2, 5, 7 and 8 only.
- **Title:** `Virtual Economy Index: Prices and Indexes for Game Items`. **Meta:** `Neutral prices, price history and indexes for virtual items across marketplaces. Counter-Strike 2 market capitalisation today: {MarketCapitalisation}.` **H1:** `The index of virtual economies`.
- **Links out:** game hub, 3 indexes, 6 tools, 50 items, 3 articles, marketplaces list. **Call to action:** search field. **Gate:** always indexable. **Advertising:** A1, A3 after section 6, A5.

### 3.2 Game hub `/cs2/` (Phase 1)

- **Purpose:** entry for "cs2 skin prices", "cs2 market".
- **Sections:** (1) statistic tiles: market capitalisation, 24 hour volume, VEI CS2 100, VEI CS2 Case Index, items tracked; (2) index chart, 90 days; (3) category cards (knives, gloves, rifles, pistols, submachine guns, heavy, cases, collections, stickers, agents, charms) with item count and lowest price; (4) movers, 5 and 5; (5) top items table, 50 rows, same columns as home; (6) newest 6 cases with price and return on investment; (7) latest 3 release pages; (8) tools strip; (9) 4 guides; (10) one line that names the source of the prices, with the notices a source asks for.
- **Title:** `CS2 Skin Prices, Cases and Market Index (Counter-Strike 2)`. **Meta:** `Compare Counter-Strike 2 skin prices across {MarketplaceCount} marketplaces. {ItemCount} items, price history, case returns and the VEI CS2 100 index.` **H1:** `Counter-Strike 2 skin prices`.
- **Links out:** every category, 50 items, 6 cases, both movers pages, all tools, 3 indexes. **Call to action:** browse a category. **Gate:** always indexable. **Advertising:** A1, A2, A3 after section 5.

### 3.3 Item list `/cs2/{category}/` and `/cs2/{category}/{weapon}/` (Phase 1)

- **Purpose:** "ak-47 skins", "cheapest rifle skins", "all knife prices".
- **Sections:** (1) H1 and a two-sentence introduction with item count and price range; (2) filter form (rarity, exterior, price band, StatTrak, collection) submitted by GET; (3) table, 50 rows per page, default sort market capitalisation descending: image, name, rarity, reference price, 24 hour, 7 day, 30 day change, 24 hour volume, listings, 30 day sparkline, watchlist button; (4) pagination; (5) sibling links (other weapons in the category, or other categories); (6) 100 to 200 words of prose.
- **Title:** `{Weapon} Skins: Prices for All {ItemCount} Skins | CS2` (category: `CS2 {Category} Prices: All {ItemCount} Skins Compared`). **Meta:** `All {ItemCount} {Weapon} skins from {LowestPrice} to {HighestPrice}, compared across {MarketplaceCount} marketplaces with 30 day change and volume.` **H1:** `{Weapon} skins and prices`.
- **Links out:** every listed item, parent, all siblings, 3 related collections, movers. **Call to action:** open an item. **Gate:** category: at least 10 items that pass the item rule; weapon: at least 5. **Advertising:** A1, A2, A5.

### 3.4 Item page `/cs2/items/{item}/` (Phase 1)

- **Purpose:** "{item} price", "{item} price history". The main search entry page.
- **Sections:** (1) H1, rarity badge, image; (2) headline: reference price of the default variant, 24 hour and 7 day badges, "updated {relative time}", low-confidence badge when applicable; (3) watchlist button and "Set alert" button (Phase 2; absent before); (4) variant selector: matrix of links, rows normal, StatTrak, Souvenir, columns five exteriors, each cell the variant's reference price; (5) marketplace comparison table for the default variant: marketplace, lowest ask as listed, total buyer price (lowest ask plus that marketplace's buyer fee from configuration), highest bid, listings, difference from reference price in percent, updated, "View" link; ordered by total buyer price ascending (PROD-1), and affiliate status never affects the order (MON-5); affiliate links labelled "Affiliate" at the link with `rel="sponsored nofollow noopener"`; (6) price chart: reference price, daily points, ranges 7 days, 30 days, 90 days (default) and 1 year as links, none longer than the prices reach; All is Plus (section 8.2); a collapsed data table of the same series; (7) statistic tiles: lowest ask, highest bid, spread (dollars and percent), 30 day high and low, all-time high and low with dates, 24 hour volume, listings, liquidity score with label, market capitalisation, marketplaces tracked; (8) float range bar with minimum, maximum and exteriors available; (9) "Found in": cases and collection with rarity tier and drop probability; (10) index membership: each index that holds a variant, with weight; (11) tool links prefilled with this item (fee calculator, profit calculator, trade-up calculator); (12) related items grid, 8 cards: 4 same weapon, 2 same collection, 2 same price band; (13) description, 80 to 200 words generated from data fields (weapon, finish, release, collection, range, price position), plus editorial text when present; (14) methodology links.
- **Title:** `{Item} Price: {MarketplaceCount} Marketplaces Compared + History`. **Meta:** `{Item} from {LowestAsk} on {CheapestMarketplace}. Compare {MarketplaceCount} marketplaces, {VariantCount} variants, price history, spread and liquidity.` **H1:** `{Item} price`.
- **Links out:** every variant, weapon list, category, collection, each containing case, up to 3 indexes, 3 tools, 8 related items, every marketplace profile in the table.
- **Call to action:** `View on {CheapestMarketplace}`; second: watchlist.
- **Structured data:** `WebPage` and `BreadcrumbList` only. The item page lists several variants, and Google does not allow one `AggregateOffer` across variants, so this page carries no `Product` markup (SEO-4); `Product` is on variant pages only (section 3.5).
- **Gate:** default variant has at least 3 marketplaces with a current price, at least 30 days of history, an image, and a known weapon and rarity (the rarity only in a game whose catalogue has rarities).
- **Advertising:** A1, A2, A3 between sections 6 and 7, A5.

### 3.5 Variant page `/cs2/items/{item}/{variant}/` (Phase 1, `noindex, follow` at release, URL-2)

- **Purpose:** "{item} stattrak field-tested price".
- **Sections:** as the item page for this variant, with the variant selector marking the current cell, plus one section after the tiles: "Compared with other variants", a table of all variants with reference price, 30 day change, listings and liquidity score. Section 13 is two generated sentences only. Canonical is the variant's own URL.
- **Title:** `{Item} ({Variant}) Price + History`. **Meta:** `{Item} {Variant} from {LowestAsk} on {CheapestMarketplace}. {MarketplaceCount} marketplaces, 30 day change {Change30Day}, liquidity {LiquidityLabel}.` **H1:** `{Item} ({Variant}) price`.
- **Links out:** parent item, all sibling variants, then as item page. **Call to action:** as item page.
- **Structured data:** `Product` with `AggregateOffer` (`lowPrice`, `highPrice`, `offerCount`, `priceCurrency` USD) describing this one variant across marketplaces, never a range across exteriors (SEO-4). It is emitted on a small test batch of released variant pages first (`docs/03-search-engine-optimisation-playbook.md` section 5.3), because Google's restricted list for product snippets names weapons and gambling-related products; a price rich result is a bonus that no forecast depends on.
- **Gate:** parent item `Indexable`; at least 3 marketplaces with a current price; at least 30 days of history; liquidity score at least 25. **Advertising:** as item page.

### 3.6 Case list `/cs2/cases/` and case page `/cs2/cases/{case}/` (Phase 1)

- **Purpose:** "{case} price", "{case} contents", "is {case} worth opening", "cs2 case prices".
- **List sections:** H1 and introduction; VEI CS2 Case Index tile and 90 day chart; table of all containers: image, name, release date, drop status (active drop pool, rare drop pool, discontinued), reference price, 7 day and 30 day change, listings, expected value, return on investment, sparkline.
- **Case page sections:** (1) to (7) as item page sections 1, 2, 3, 5, 6, 7 (no variant selector, no float bar); then (8) expected value panel: case price, key price, total cost, expected value, return on investment, chance of profit, calculated time; (9) contents table grouped by rarity tier: item (link), tier probability, per-item probability, price range across variants, probability-weighted value, contribution to expected value in dollars and percent; (10) chart of case price against expected value, 90 days; (11) factual text: release date, drop status, collection; (12) related: 4 similar cases; (13) methodology links. Pages are factual: no "open now" wording, no links to case-opening sites (POS-5).
- **Title:** `{Case}: Price, Contents and Expected Value`. **Meta:** `{Case} costs {ReferencePrice}. Expected value {ExpectedValue} per opening including the key, return {ReturnOnInvestment}. Full contents with odds and prices.` **H1:** `{Case}: price, contents and expected value`. List title: `CS2 Case Prices and Expected Value: All {CaseCount} Cases`.
- **Links out:** every content item, collection, case index, expected value tool prefilled, 4 similar cases. **Call to action:** `Open the expected value calculator`.
- **Structured data:** `Product` on a test batch of 10 cases first (SEO-4); breadcrumb only for the rest until the test is read. Google's restricted list for product snippets names gambling-related products and weapons, so the markup may never show a price; no forecast depends on it.
- **Gate:** at least 3 marketplaces with a current case price, 30 days of history, complete contents list, and an expected value for today (section 4.1: prices cover at least 90 percent of openings). A capsule or package has no published odds and so no expected value; there 90 percent of its items need a price. **Advertising:** A1, A2, A3 after section 9.

### 3.7 Collection list and page `/cs2/collections/{collection}/` (Phase 1)

- **Purpose:** "{collection} skins", "{collection} prices".
- **Sections:** (1) H1 and tiles: item count, cheapest item, most expensive item, cost of one of each item (sum of default variant reference prices), release date; (2) items grouped by rarity tier, table: image, name, float range, reference price, 30 day change, listings; (3) trade-up paths: for each tier, the cheapest input and the outcomes one tier above with prices; (4) cases that contain the collection; (5) 4 related collections; (6) prose, 80 to 150 words.
- **Title:** `{Collection}: All {ItemCount} Skins and Prices`. **Meta:** `Every skin in {Collection} from {LowestPrice} to {HighestPrice}, with float ranges, trade-up paths and 30 day price change.` **H1:** `{Collection}`.
- **Links out:** every item, cases, trade-up calculator prefilled, 4 collections. **Call to action:** open an item. **Gate:** at least 70 percent of the collection's items pass the item rule. **Advertising:** A1, A2.

### 3.8 Sticker, agent, charm and other class pages `/cs2/stickers/`, `/cs2/agents/`, `/cs2/charms/` (Phase 1)

These reuse the item list and item page templates. Differences: no variant selector and no float bar; list filters are tournament, team, finish (stickers), faction (agents). Sticker items add a "capsule" row in "Found in". Titles: `{Sticker} Sticker Price + History`, `{Agent} Agent Price + History`, `{Charm} Charm Price + History`. Gate: as the item page. Because sticker count is large and many are thin, class lists need at least 20 passing items.

### 3.9 Movers `/cs2/movers/gainers/` and `/cs2/movers/losers/` (Phase 1)

- **Purpose:** "cs2 skins rising", daily return visits.
- **Sections:** (1) H1 and "as of" time; (2) window links 24 hours (default), 7 days, 30 days (`?window=7-days`, canonical to the bare URL); (3) filter form: minimum price, category; (4) table, top 50: rank, image, variant name, reference price, change in the window, price at window start, 24 hour volume, liquidity score, sparkline; (5) link to the opposite page; (6) one paragraph on the eligibility rule. Eligible variants: reference price at least 1.00 dollar, at least 3 marketplaces, liquidity score at least 40, not low confidence. Recalculated hourly.
- **Title:** `CS2 Skin Price Gainers Today: Top 50 Rising Skins` (losers: `CS2 Skin Price Losers Today: Top 50 Falling Skins`). **Meta:** `The 50 Counter-Strike 2 skins that {rose|fell} most in the last 24 hours, filtered for real liquidity. Updated hourly.` **H1:** `Biggest Counter-Strike 2 price {gainers|losers}`.
- **Every game:** the pages exist at `/{gameSlug}/movers/gainers/` and `/{gameSlug}/movers/losers/`. A game may have eligibility rules of its own in `Movers:Games:{gameSlug}`. A game whose prices come from its own exchange has one marketplace, prices in its own currency (URL-3), a lowest value traded in 24 hours, and the rule that a move counts only when the prices in force during the last 3 hours and those around the start of the window do not overlap (`SteadyPrices`), because one careless trade can set such a price. The traded value counts at the lower price of the two ends of the window, and where the source gives buy orders a change above `ConfirmedByBuyOrdersAbovePercent` counts only when the highest buy order has made at least half of it. Every game except Counter-Strike 2 needs an entry; a test checks it.
- **What moved today, `/movers/`:** the largest rises and falls of the last 24 hours in every released game, read from the stored lists, each item once and only with a served page. A game with enough moves shows them as the market map: the largest rises and falls in turn, the most money first. A game with fewer shows cards. Each game has links to the lists and the hub of each game. The largest rise opens the page. It is in the sitemap once a game has a move.
- **Links out:** 50 items, opposite page, indexes list. **Call to action:** open an item; from Phase 2 "Get daily movers" (conditional: only if the daily digest of section 6.5 is built). **Gate:** at least 20 eligible rows. **Advertising:** A1, A3 after the table.

### 3.10 Update or release page `/cs2/updates/{slug}/` (Phase 1)

- **Purpose:** "{new case} skins", "cs2 update {date}"; speed matters most.
- **Sections:** (1) H1, published and updated dates, author; (2) summary, 3 bullets; (3) "What was added": table of new items with rarity, first observed price, current reference price and change since first observation (shows "Price pending" until 2 marketplaces list the item); (4) market effect: index change since the update and the top 5 movers since the update; (5) editorial body, 300 to 800 words; (6) related case and collection pages; (7) sources.
- **Title:** `{UpdateName}: New Skins, Prices and Market Effect`. **Meta:** from front matter. **H1:** `{UpdateName}`.
- **Links out:** every new item, case, collection, index. **Call to action:** `Track these prices` (watchlist, Phase 2) or open the case page. **Gate:** hand-written; indexable on publish, pinged through IndexNow (SEO-5). **Advertising:** A1, A3, A5.

### 3.11 Marketplace list `/marketplaces/` (Phase 1)

- **Purpose:** "cs2 marketplaces", "best site to buy cs2 skins".
- **Sections:** H1 and introduction; table: marketplace, type (Steam, peer to peer, bot, order book), seller fee, buyer fee, cash-out possible, items tracked, share of tracked items where it has the lowest ask, median price against Steam in percent, updated; notes on what is excluded and why (gambling sites, sites without a permitted data source, DATA-4); links to comparisons.
- **Title:** `CS2 Skin Marketplaces Compared: Fees and Prices`. **Meta:** `{MarketplaceCount} Counter-Strike 2 marketplaces compared on fees, price level against Steam and item coverage. Neutral data, no marketplace owns this site.` **H1:** `Counter-Strike 2 marketplaces compared`. **Gate:** always indexable. **Advertising:** A1, A3.

### 3.12 Marketplace profile `/marketplaces/{marketplace}/` (Phase 1)

- **Purpose:** "{marketplace} fees", "{marketplace} review", "is {marketplace} legit".
- **Sections:** (1) H1, logo, tiles: seller fee, buyer fee, deposit fee, withdrawal fee, payment and cash-out methods, items tracked, median price against Steam, founded, operator company and country; (2) fee table with every configured fee and the date it was last checked; (3) price level chart: median difference from reference price, 90 days; (4) "Cheapest here": 20 items where this marketplace has the lowest ask, with the saving against the second lowest; (5) editorial review, 400 to 800 words, from `/content/marketplaces/`; (6) questions and answers as plain headings (no `FAQPage` markup, SEO-4); (7) comparisons with other marketplaces.
- **Title:** `{Marketplace} Fees, Prices and Review ({Year})`. **Meta:** `{Marketplace} charges sellers {SellerFee} and buyers {BuyerFee}. See how its prices compare with {MarketplaceCount} other marketplaces on {ItemCount} items.` **H1:** `{Marketplace}: fees, prices and review`.
- **Links out:** up to 5 comparison pages, profit calculator prefilled, 20 items, fee methodology. **Call to action:** `Visit {Marketplace}` (labelled when affiliate). **Gate:** at least 500 items with a current price, fee data verified within 90 days, review text of at least 400 words. **Advertising:** A1, A3.

### 3.13 Marketplace comparison `/marketplaces/{a}-vs-{b}/` (Phase 1)

- **Purpose:** "{a} vs {b}". Alphabetical order is canonical; the reverse order redirects with status 301.
- **Sections:** (1) H1, both marketplaces as two halves, and below them one round per measure (median price, each fee, number of prices) with both numbers and a mark at the better one. No total and no winner of the page: the site does not rank marketplaces; (2) a fee that one number cannot state, in words; (3) basket comparison: total lowest ask of the VEI CS2 100 constituents available on both, and the difference; (4) payment and cash-out methods; (5) item table, 50 rows with the largest absolute price difference among items with liquidity score at least 50: item, price on each, difference; (6) editorial paragraph, 100 to 200 words; (7) links to both profiles.
- **Title:** `{A} vs {B}: Fees and Prices Compared ({Year})`. **Meta:** `{A} or {B}? Seller fee {FeeA} against {FeeB}; on {CommonItemCount} shared items {CheaperMarketplace} is cheaper by a median {MedianDifference}.` **H1:** `{A} vs {B}`.
- **Links out:** both profiles, 50 items, profit calculator prefilled with both. **Call to action:** `Calculate profit between {A} and {B}`. **Gate:** both profiles `Indexable`; at least 100 items with a current price on both (search playbook section 2.2); one of the chosen pairs (search playbook section 7.3). **Advertising:** A1, A3.

### 3.14 Index list `/indexes/` and index page `/indexes/{index}/` (Phase 1)

- **Purpose:** "cs2 market cap", "cs2 skin index", "cs2 case index". Slugs: `cs2-100`, `cs2-case-index`, `cs2-market-capitalisation`.
- **List sections:** H1; one row per index: name, value, 24 hour, 7 day, 30 day change, 90 day sparkline, one-sentence definition.
- **Index page sections:** (1) H1, value, 24 hour change, last daily close with date; (2) index chart, ranges as on item pages; (3) tiles: 7 day, 30 day, 1 year change, all-time high and low with dates, constituents, base date, last rebalance; (4) constituents table: rank, variant, weight in percent, reference price, 24 hour change, contribution to the index 24 hour change in points (the market capitalisation page shows the top 100 contributors and value by category instead); (5) methodology summary, 100 words, with a link; (6) "Cite this" box with the value, date and a permanent link; (7) daily closes download as CSV, free with attribution under Creative Commons Attribution 4.0 (PROD-6), and embed code, also free with attribution (Phase 3); (8) other indexes.
- **Title:** `{IndexName}: {Value} ({Change24Hour}) Today`. **Meta:** `{IndexName} tracks {OneLineDefinition}. Current value {Value}, 30 day change {Change30Day}. Daily close, constituents and methodology.` **H1:** `{IndexName}`.
- **Links out:** every constituent shown, methodology page, other indexes, statistics pages. **Call to action:** `Cite this index`. **Gate:** at least 30 daily closes and a published methodology page. **Advertising:** A1, A2.

### 3.15 Statistics page `/statistics/{topic}/` (Phase 2)

- **Purpose:** citation-ready numbers: "cs2 market size", "most expensive cs2 skins". Launch topics: `cs2-market-size`, `cs2-case-prices`, `most-expensive-cs2-skins`, `cs2-marketplace-fees`, `cs2-skin-price-trends`.
- **Sections:** (1) H1 and "as of" date; (2) key figures, 5 to 8 one-sentence statistics each with value, date and source; (3) one chart with data table; (4) one ranked table, 10 to 25 rows; (5) "Cite this page" box with a suggested citation; (6) method and limits, 100 to 200 words; (7) related indexes and articles. Figures refresh daily; text is hand-written.
- **Title:** `{Topic} Statistics ({MonthYear})`. **Meta:** from front matter with `{HeadlineFigure}`. **H1:** `{Topic} statistics`. **Call to action:** `Cite this page`. **Gate:** every key figure resolves to a value. **Advertising:** A1, A5.

### 3.16 Tool page `/cs2/tools/{tool}/` (Phase per tool, section 5)

- **Sections:** (1) H1 and one short sentence; (2) the tool, opened with a real item: answer, item, results and a strip of pictures to choose from (design document section 4.8); (3) related articles; (4) the other tools as pictures. Show, do not tell (owner, 2026-12-23): no typing where a tap or a slider does it, nothing folded away, and no worked example, formula or questions on the page; these stand in the article about the tool. An example or a recommendation of the page itself uses only prices that several marketplaces confirm. A tools hub at `/cs2/tools/` shows all tools as pictures.
- **Title, meta, H1:** per tool in section 5. **Links out:** the other tools, related articles, the item. **Call to action:** none. **Gate:** always indexable; URLs with a query string canonicalise to the bare URL (URL-4). **Advertising:** A2, A3 below the result; nothing above the calculator on mobile.

### 3.17 Article `/learn/{slug}/`, hub `/learn/` (Phase 1)

- **Sections:** H1, author, published and updated dates, reading time; key takeaways (3 bullets); table of contents; body with live data embeds; sources; author box; 3 related articles and 1 related tool. **Title:** front matter `title`. **Meta:** front matter `description`. **H1:** front matter `title`. **Links out:** 3 to 8 contextual links to data pages, at least 1 tool. **Call to action:** the related tool; from Phase 2 the newsletter form (conditional on the sign-up test, section 6.5). **Structured data:** `Article`. **Advertising:** A1, A3 after every fifth paragraph (at most 3), A5.

### 3.18 Glossary `/glossary/` and term `/glossary/{term}/` (Phase 1)

- **Sections:** H1 (the term); definition in the first 50 words; explanation, 100 to 300 words; one example with a live number where possible; related terms (3 to 6); links to pages that show the concept. **Title:** `What Is {Term}? Counter-Strike 2 Glossary`. **Meta:** the first 150 characters of the definition. **H1:** `{Term}`. **Call to action:** the related tool or data page. **Advertising:** A3, A5.

### 3.19 Methodology `/methodology/` and `/methodology/{metric}/` (hub Phase 0, metric pages Phase 1)

One page per metric in section 4. **Sections:** H1; definition in one sentence; formula; inputs and sources; edge cases; worked example; change log (date and change); related metrics. **Title:** `How We Calculate {Metric}`. **H1:** `{Metric}: methodology`. **Call to action:** none. **Advertising:** none.

### 3.20 Search results `/search/` (Phase 1, `noindex`)

GET form with `q` (2 to 80 characters). **Sections:** query echo and result count; type tabs as links (All, Items, Cases, Collections, Marketplaces, Articles, Glossary); results list, 20 per page: image, name, type, reference price, 7 day change; when empty: three suggestions (check spelling, browse categories, popular items). **Title:** `Search: {Query}`. **Advertising:** A1.

### 3.21 Static and company pages

| Page | Phase | Sections | Title |
|---|---|---|---|
| Pricing `/pricing/` | 3 (a test version runs from Phase 1) | H1; monthly and yearly switch as links; three tier columns with price and button; tier matrix (section 8.1); questions; refund and withdrawal terms. No advertising. From Phase 1 a test version with "Notify me" buttons instead of checkout is the pricing experiment (MON-2, gate C); checkout is added in Phase 3 at the tested prices. | `Pricing: Free, Plus and Pro` |
| About `/about/` | 0 | Mission and neutrality (POS-2); what we refuse (POS-5); data sources; operator details; authors; contact | `About Virtual Economy Index` |
| Press `/press/` | 2 | Boilerplate; current index values with "cite this" text; chart downloads; logo files; coverage list; press contact with response time | `Press and Media Kit` |
| Contact, authors, legal | 0 | As named in the URL scheme | `{PageName}` |

### 3.22 Account pages `/account/...` (Phase 2; `noindex`; no advertising)

| Page | Sections |
|---|---|
| `/account/sign-in/` | Email magic link form (the first method, Phase 2, TECH-11); Steam button ("We receive only your public Steam identifier") once Steam sign-in ships with the linked portfolio (section 6.4); Google button (Phase 3) |
| `/account/` dashboard | Portfolio value tile and 30 day chart; "My movers" (watchlist items by 24 hour change); alerts recently triggered; first-run steps: import inventory, add 5 suggested watchlist items, create 1 prefilled alert |
| `/account/watchlist/` | Table: item, reference price, 24 hour, 7 day, 30 day change, price when added, change since added, alert button, remove |
| `/account/alerts/` | Table: target, condition, channels, state, last triggered; create form; history of the last 50 notifications |
| `/account/portfolios/` and `/account/portfolios/{identifier}/` | Section 6.4 |
| `/account/settings/` | Email, connected sign-ins, channels, currency, time zone, newsletter, export my data, delete account |
| `/account/billing/` | Phase 3: plan, renewal date, invoices link to the merchant of record (MON-3) |

## 4. Derived metrics

Each metric has a methodology page (DATA-3). All formulas are implemented once in `VirtualEconomyIndex.Domain`. All thresholds are configuration (TECH-13).

**Eligible marketplace (for a variant):** connector enabled, price current (section 2.3), at least 1 listing, and not rejected by the outlier filter.

**Outlier and manipulation filter:** compute the preliminary median of current lowest asks. Reject a marketplace whose lowest ask is below 0.5 times or above 2.0 times that median when at least 3 marketplaces are present. With exactly 2 that are more than 3.0 times apart, reject the higher. With fewer than 3, reject a price above 2.0 times the previous daily close, unless two marketplaces agree on it. Additionally, if the resulting reference price moves more than 50 percent from the previous hourly value, hold the previous value until the move is confirmed by two consecutive hourly calculations. A variant under hold is excluded from movers.

| Metric | Definition |
|---|---|
| Lowest ask | Minimum current lowest listing price across eligible marketplaces, without buyer fees. Carries its marketplace name. |
| Highest bid | Maximum current buy order across marketplaces that publish buy orders. `—` when none. |
| Reference price | Median of lowest asks across eligible marketplaces (even count: mean of the two middle values), rounded to cents. Steam counts as one marketplace. With 1 or 2 eligible marketplaces the result carries the low-confidence badge. With none, there is no reference price. Recalculated every 5 minutes (PROD-3); an hourly value is stored for history, and the daily close is the last value before 00:00. |
| Spread | Lowest ask minus highest bid, in dollars; spread percent = spread ÷ lowest ask × 100. A negative spread is shown as is with the label "crossed market". |
| 24 hour change | Reference price now ÷ hourly reference price 24 hours ago − 1. |
| 7 day and 30 day change | Reference price now ÷ daily close 7 (or 30) days ago − 1. `—` when the earlier value is missing; no interpolation. |
| Volume | Units sold in the last 24 hours, summed over marketplaces that report sales. Verify which connectors report sales; fallback: show `—`, state the number of reporting marketplaces beside the value, and never estimate. |
| Listings | Sum of listed quantity across eligible marketplaces. |
| Liquidity score | Integer 0 to 100: `round(100 × (0.40·V + 0.30·L + 0.20·M + 0.10·S))` with `V = min(1, log10(1 + average daily volume over 7 days) ÷ log10(101))`, `L = min(1, log10(1 + listings) ÷ log10(501))`, `M = min(1, eligible marketplaces ÷ 8)`, `S = 1 − min(1, max(0, spread percent) ÷ 30)`. When volume is unavailable its weight moves to L (0.70); when no bid exists S = 0. Labels: 0 to 24 "Very low", 25 to 49 "Low", 50 to 74 "Medium", 75 to 100 "High". |
| Market capitalisation of a variant | Reference price × listed supply, where listed supply is the median of the daily listings total over the last 7 days. The interface label is "Listed market capitalisation", because total existing supply is not available from permitted sources (DATA-4). An item's value is the sum over its variants. Known limit: an item listed on two marketplaces at once is counted twice. |
| Market capitalisation of a game | Sum of variant market capitalisation over all variants with a reference price from at least 2 eligible marketplaces. |
| All-time high and low | Maximum and minimum daily close since our first observation, with dates; labelled "since {FirstObservationDate}". A new extreme needs the low-confidence badge to be absent. |

### 4.1 Case expected value and return on investment

`ExpectedValue = Σ over tiers [ P(tier) × mean over items in the tier of ItemValue ]`

`ItemValue = Σ over exteriors [ P(exterior) × ( P(StatTrak) × StatTrakPrice + (1 − P(StatTrak)) × NormalPrice ) ]`

- Tier probabilities (configuration; Valve's published odds, Verify): Mil-Spec 79.92 percent, Restricted 15.98, Classified 3.20, Covert 0.64, rare special item 0.26. `P(StatTrak)` = 10 percent where the case offers StatTrak. Items within a tier are equally likely.
- `P(exterior)`: a raw float is drawn from the bands Factory New 3 percent, Minimal Wear 24, Field-Tested 33, Well-Worn 24, Battle-Scarred 16 (uniform inside each band), then mapped as `minimum + raw × (maximum − minimum)` for the item's range; the exterior probability is the share that lands in each exterior. Verify; fallback is this model, stated on the methodology page.
- Prices are reference prices. A variant without one uses the last daily close up to 7 days old; otherwise it is excluded and its probability is spread over the other variants of the same item. An expected value is shown only when prices cover at least 90 percent of all openings, and at least 50 percent of the openings of every single rarity (both in configuration); variants count by their chance, not by their number. A rarity without items counts as not covered. The page states how much is covered.
- `Cost = case reference price + key price` (key price in configuration, default 2.49 dollars; cases that need no key use 0). Containers with different mechanics (sealed terminals): Verify; fallback is to show contents without expected value.
- `ReturnOnInvestment = (ExpectedValue − Cost) ÷ Cost`. `ChanceOfProfit` = total probability of outcomes whose price exceeds Cost.

### 4.2 Indexes

Shared rules: values are chain-linked. Between rebalances `Index(t) = Index(r) × Σ w_i × ( P_i(t) ÷ P_i(r) )`, where r is the last rebalance, `w_i` the weight fixed at r and P the reference price. The first value is exactly 1,000.00 on the base date, which is the first day after a daily close at which the index has its full constituent set (`BaseDateUtc` in configuration is the earliest day; the daily close stores the day it really started). Values for earlier days are backcast from imported history (DATA-10). The value is recalculated hourly; the daily close is the 00:00 value and is never revised except through a dated correction on the methodology page. Rebalancing happens on the first day of each month at 00:00 using data up to the previous close. A constituent without a reference price keeps its last price for up to 7 days, and is then removed with its weight spread pro rata over the rest at that day's close.

| Index | Definition |
|---|---|
| **VEI CS2 100** | Constituents: 100 variants of weapon skins, knives and gloves (no containers, stickers, agents, charms or Souvenir variants). Eligibility: at least 3 eligible marketplaces on at least 25 of the last 30 days (the last day before the base date for the first constituents, DATA-10), reference price at least 5.00 dollars, liquidity score at least 50. At most one variant per item: the one with the highest listed market capitalisation. Selection: the top 100 by 30 day median listed market capitalisation (that of the last day for the first constituents). Weights: proportional to that capitalisation, capped at 5 percent each with the excess redistributed pro rata until no weight exceeds the cap. |
| **VEI CS2 Case Index** | Constituents: every weapon case (not sticker capsules, Souvenir packages, graffiti or music kit boxes) with at least 3 eligible marketplaces and 14 days of history. Equal weights, reset at each monthly rebalance; a new case enters at the first rebalance after it qualifies. |
| **CS2 listed market capitalisation** | The market capitalisation of the game from section 4, in dollars, not rebased. Daily close and hourly value. Its page states that it measures listed supply. |

## 5. Free tools

All tools are free on every tier (MON-1), live under `/cs2/tools/`, keep their state in the query string, and work without JavaScript as a GET form that returns the full page with the result (TECH-2). JavaScript only recalculates as the visitor types and adds item search suggestions. Invalid input re-renders the form with a message beside the field and no result. Money inputs accept 0.01 to 1,000,000.00 with a dot or comma decimal separator.

### 5.1 Steam Market fee calculator `/cs2/tools/steam-fee-calculator/` (Phase 0)

- **Inputs:** `mode` (`buyer-pays` or `seller-receives`, default `buyer-pays`); `amount` in dollars (minimum 0.03 in `buyer-pays`, 0.01 in `seller-receives`); `quantity` (integer 1 to 1,000, default 1).
- **Formula (exact, in cents):** `fee(r) = max(1, floor(0.05 × r)) + max(1, floor(0.10 × r))`. The buyer pays `r + fee(r)`. For a buyer price p, seller proceeds are the largest r with `r + fee(r) ≤ p`; find it by starting at `floor(p ÷ 1.15) + 2` and decreasing r until the condition holds. Never use a flat percentage. The two rates (Steam fee 5 percent, Counter-Strike 2 publisher fee 10 percent) are configuration; Verify the publisher rate.
- **Outputs:** seller receives, Steam fee, game fee, buyer pays, effective fee percent, totals for the quantity. Because not every buyer price is reachable, also show "Actual buyer price" `r + fee(r)` when it is below the entered amount.
- **Worked examples:** seller receives 25.00 dollars: fee = 125 + 250 = 375 cents, buyer pays 28.75. Buyer pays 1.00 dollar: r = 88 (88 + 4 + 8 = 100), seller receives 0.88. Buyer pays 0.45: r = 40 gives 46, r = 39 gives 43, so the seller receives 0.39 and the actual buyer price is 0.43.
- **Query string:** `?mode=buyer-pays&amount=1.00&quantity=1`. **Title:** `Steam Market Fee Calculator (Exact to the Cent)`. **H1:** `Steam Market fee calculator`.

### 5.2 Float range lookup `/cs2/tools/float-ranges/` (Phase 0 for the static table, Phase 1 for item lookup)

- **Inputs:** `item` (slug, optional) or `minimum` and `maximum` (0.00 to 1.00, minimum below maximum); optional `float` (0 to 1).
- **Rules:** Factory New `0.00 ≤ f < 0.07`, Minimal Wear `0.07 ≤ f < 0.15`, Field-Tested `0.15 ≤ f < 0.38`, Well-Worn `0.38 ≤ f < 0.45`, Battle-Scarred `0.45 ≤ f ≤ 1.00`.
- **Outputs:** the exteriors that exist for the range, each with its float interval and its share of the range; the exterior of the entered float; reference price per exterior when an item is chosen.
- **Worked example:** range 0.10 to 0.70: no Factory New; Minimal Wear 0.10 to 0.15 (8.3 percent), Field-Tested 0.15 to 0.38 (38.3), Well-Worn 0.38 to 0.45 (11.7), Battle-Scarred 0.45 to 0.70 (41.7). Float 0.1500 is Field-Tested.
- **Query string:** `?item=ak-47-redline&float=0.15`. **Title:** `CS2 Float Ranges and Wear Values Lookup`.

### 5.3 Marketplace profit calculator `/cs2/tools/profit-calculator/` (Phase 1)

- **Inputs:** `buy` and `sell` (marketplace slugs, required, may be equal); `buy-price` and `sell-price`; `item` (optional; fills both prices with current lowest asks); `include-withdrawal` (default off); `quantity` (1 to 1,000).
- **Fee configuration per marketplace:** `FeeModel` (`Percentage` or `SteamExact`), `BuyerFeePercent`, `SellerFeePercent`, `DepositFeePercent`, `WithdrawalFeePercent`, `VerifiedOnDate` (keys under `Marketplaces:<Name>:Fees`, `docs/06-architecture.md` section 8). Each fee amount is rounded half up to the cent.
- **Formulas:** `Cost = buy price × (1 + BuyerFeePercent + DepositFeePercent)`. `Proceeds = sell price × (1 − SellerFeePercent)`, then `× (1 − WithdrawalFeePercent)` when included. With `SteamExact`, the buy price is what the buyer pays and proceeds come from section 5.1. `Profit = Proceeds − Cost`; `ReturnOnInvestment = Profit ÷ Cost`; `BreakEvenSellPrice` = the lowest sell price in cents with Proceeds ≥ Cost.
- **Outputs:** cost, proceeds, each fee line, profit, return on investment, break-even sell price, and a note when proceeds on Steam are wallet balance that cannot be cashed out.
- **Worked example (illustrative fees):** buy at 50.00 with no buyer fee; sell at 56.00 with a 2 percent seller fee: proceeds 54.88, profit 4.88, return 9.8 percent, break-even sell price 51.03.
- **Query string:** `?buy=skinport&sell=csfloat&buy-price=50.00&sell-price=56.00`. **Title:** `CS2 Marketplace Profit Calculator (All Fees Included)`.

### 5.4 Case expected value calculator `/cs2/tools/case-expected-value/` (Phase 1)

- **Inputs:** `case` (slug, required; default the newest case); `case-price` and `key-price` (optional overrides); `quantity` (1 to 10,000).
- **Outputs and formulas:** section 4.1: cost, expected value, return on investment, chance of profit, expected result for the quantity, and the contents table. A fixed sentence states that expected value is a long-run average and most openings return less than the cost.
- **Worked example (illustrative):** tier means 0.40, 2.10, 9.50, 48.00 and 620.00 dollars: expected value = 0.7992×0.40 + 0.1598×2.10 + 0.032×9.50 + 0.0064×48.00 + 0.0026×620.00 = 2.88. Case 0.90 plus key 2.49 = 3.39. Return = (2.88 − 3.39) ÷ 3.39 = −15.1 percent.
- **Query string:** `?case=kilowatt-case&quantity=10`. **Title:** `CS2 Case Expected Value and Return Calculator`.

### 5.5 Inventory value `/cs2/tools/inventory-value/` (Phase 2)

- **Inputs:** `profile`: a Steam profile URL (`/id/{name}` or `/profiles/{17 digits}`) or a 17 digit Steam identifier; or the "Use my Steam account" button for signed-in visitors.
- **Process:** resolve the identifier, queue a fetch of the public Counter-Strike 2 inventory (one fetch per profile per hour, cached; per-visitor limit 5 profiles per hour), match items to variants by market name, value at reference price.
- **Outputs:** total value, item count, priced and unpriced counts, top 10 items, value by category, 24 hour and 7 day change of the same holdings; table of all holdings: item, quantity, reference price, total, 7 day change. Buttons: "Track this daily" (creates a portfolio after sign-in) and "Create value card".
- **States:** queued (the fetch runs at the next scheduled job call, so a result usually takes up to 5 minutes (TECH-4) and the page says so; it refreshes itself every 15 seconds with a meta refresh, so it works without JavaScript), done, private inventory (instructions to make it public), not found, Steam unavailable (retry later; show the cached result with its date if one exists).
- **Worked example:** 2 × case at 0.90, 1 × skin at 31.20, 1 × sticker without a price: total 33.00 dollars, 4 items, 3 priced, 1 unpriced.
- **Build order:** this tool without an account is the "basic import" and carries the demand test for inventory tracking (gate C; VAL-E08 in `docs/14-assumptions-evidence-and-validation.md`): completion rate and return within 7 days are measured against the thresholds there. "Track this daily" and "Create value card" belong to the portfolio (section 6.4) and are conditional on that test (EVD-3).
- **Privacy:** results for a visitor who is not signed in are stored 24 hours and are reachable only through an unguessable result link; the query string holds only that token (`?result={token}`), never the profile. **Title:** `CS2 Inventory Value Calculator (Steam)`.

### 5.6 Trade-up contract calculator `/cs2/tools/trade-up-calculator/` (Phase 2)

- **Inputs:** 10 rows of `item` (variant slug), `float` (within the item's range) and `price` (default: reference price). Validation: all ten the same rarity, all StatTrak or all normal, no Souvenir, rarity below Covert. Covert inputs: exactly 5, producing a knife or gloves from the inputs' cases (rule added in 2025; Verify; fallback: Covert inputs are rejected with an explanation).
- **Formulas:** for each collection c with `n_c` inputs and `m_c` items one rarity above: each such item has probability `(n_c ÷ 10) × (1 ÷ m_c)`. Output float `= OutputMinimum + mean(input floats) × (OutputMaximum − OutputMinimum)`; Verify whether the game now normalises each input float within its own range first; a configuration flag switches the formula. The output exterior follows section 5.2. `ExpectedValue = Σ probability × reference price of the outcome variant`; `Cost = Σ input prices`; profit, return on investment and chance of profit as in section 4.1. A toggle applies the exact Steam fee to outcomes.
- **Worked example:** 7 inputs from collection A (2 outcomes) and 3 from collection B (3 outcomes): each A outcome 35 percent, each B outcome 10 percent. Mean float 0.12 into an outcome range 0.00 to 0.80 gives 0.0960, Minimal Wear. Outcome prices 30, 12, 40, 8 and 5 dollars: expected value 10.50 + 4.20 + 4.00 + 0.80 + 0.50 = 20.00. Inputs cost 10 × 1.80 = 18.00: profit 2.00, return 11.1 percent, chance of profit 45 percent.
- **Query string:** `?input-1=slug:0.12:1.80&…&input-10=…&stattrak=0`. **Title:** `CS2 Trade-Up Calculator: Odds, Float and Profit`.

### 5.7 Deferred tools

| Tool | Why deferred |
|---|---|
| Float checker by inspect link, float database | Needs a pool of Steam accounts querying the game coordinator: against DATA-4, fragile, ban risk |
| Screenshot and 3D inspect | Needs the coordinator and a render farm; link out instead |
| Pattern lookup (Case Hardened, Fade, Doppler) | Needs a licensed or self-generated pattern data set; revisit in Phase 3 |
| Sticker craft calculator | Low value without reading applied stickers; Phase 3 |
| Game currency converter | Belongs to the currency board, Phase 5 (phase table, section 10 of the decisions file) |

## 6. Accounts and retention features (Phase 2)

**Build order (POS-4, EVD-3, gate C).** Search is the main source of visits for a neutral data site, and no evidence shows that any one retention feature causes return visits, so Phase 2 builds what the demand tests support, not everything in this section. The specifications below are kept in full; "conditional" means the feature is built only after its demand test has passed its threshold in `docs/14-assumptions-evidence-and-validation.md`, and a feature that fails is not built.

| Feature | Status | Demand test (running by the end of Phase 1; experiment identifiers are those of the validation document) |
|---|---|---|
| Sign-in (6.1), watchlist (6.2) | Phase 2 | None needed; small |
| Price alerts by email (6.3) | Conditional | VAL-E06: a labelled "notify me" form on item pages, shown to a random half of page views |
| Alert channels beyond email: Telegram, Discord, web push, webhook (6.3) | Conditional, each channel separately | VAL-E07: tick boxes for each channel on the same form |
| Inventory value by pasted profile, the basic import (5.5) | Phase 2 | It carries the test for inventory tracking |
| Portfolio: daily tracking, value history, value card (6.4) | Conditional | VAL-E08: completion of the basic import and return within 7 days |
| Weekly email and daily digest (6.5) | Conditional | VAL-E10: inline sign-up box on index and movers pages |
| Browser extension, bots, automated social posting (`docs/04-traffic-growth-and-retention-playbook.md`) | Conditional; extension Phase 3 at the earliest | VAL-E09: "notify me" button for the extension; VAL-E13: four weeks of chart posts by hand |
| Paid tiers (section 8) | Conditional; Phase 3 at tested prices | VAL-E11: pricing experiment (MON-2) |

### 6.1 Sign-in

Methods (TECH-11): email magic link first, in Phase 2; Steam OpenID when the feature that uses it ships (the portfolio linked to a Steam identifier, section 6.4); Google in Phase 3. No passwords. Nothing for sign-in (email provider, Steam or Google registration) is set up before Phase 2 (MIN-1). A magic link is valid 15 minutes and usable once. Sessions last 30 days, sliding. From Steam we store the Steam identifier, display name and avatar URL only. Several methods can be linked to one account in settings. An action started while signed out (watch, alert) completes after sign-in. Account deletion removes all personal data within 24 hours and public cards immediately.

### 6.2 Watchlist

- **Stories:** "As Kasper I press Watch on an item page and see it on my watchlist with the change since I added it." "As Marta I see my watched items sorted by 24 hour change on my dashboard."
- **Without an account (built 2026-12-22):** the star works before accounts exist. The list is kept in the browser (local storage key `watchlist`: `{"version":1,"entries":[{"path":"/cs2/items/ak-47-redline/","addedAt":"..."}]}`, up to the free limit of 200 entries) and `/account/watchlist/` shows it with prices, the 24 hour change and the change since the day each entry was added. The server stores nothing. Entries are items, one version of an item, or cases. The list needs JavaScript, because only the browser knows it; without it the page says so. ACC-017 and ACC-018 import this list into the account and extend this page instead of building a second one.
- **States:** not watching, watching (`aria-pressed`), limit reached (inline message with the limit, and from Phase 3 an upgrade link).
- **Limits:** Free: 1 watchlist, 200 entries (MON-1). Plus and Pro: 10 named watchlists, 500 entries each. Entries are variants, cases or indexes.

### 6.3 Price alerts

| Type | Parameters | Fires when |
|---|---|---|
| Price above / below | Variant or case; threshold in dollars; basis: reference price (default) or lowest ask | The basis crosses the threshold |
| Percent change | Target; window 24 hours or 7 days; threshold 1 to 90 percent; direction up, down or either | The change metric reaches the threshold |
| New all-time high / low | Target with at least 90 days of history | A daily close sets a new extreme |
| Index move | Index; daily close change of 0.5 to 20 percent, or level above / below | Evaluated at the daily close |

- **Channels:** alerts are built only if the alert demand test passes, and then by email first. Each other channel below is conditional on its own result in the channel test (EVD-3, gate C; section 6 build order). Email (verified address), Telegram (the visitor opens the bot with a one-time start token), Discord (the visitor pastes a webhook URL on `discord.com`; a test message must succeed), web push (needs JavaScript and browser permission; the one feature exempt from TECH-2). Pro adds a generic HTTPS webhook with a JSON body (MON-2).
- **Evaluation:** after each reference price calculation, which runs every 5 minutes (PROD-3); lowest-ask alerts after each ingestion cycle, at most every 5 minutes.
- **States:** active, triggered (one-time alerts stop here), cooling down, paused, channel failed.
- **Throttling:** default is one-time. A repeating alert waits 24 hours after firing and re-arms only after the value has moved back across the threshold by 2 percent. At most 20 notifications per user per channel per day (Pro: 200); the rest are merged into one summary message. Optional quiet hours in the user's time zone hold messages until they end. Three consecutive delivery failures disable the channel and send one email.
- **Limits (MON-1, MON-2):** Free 50 active alerts on every channel that exists, Plus 500, Pro 5,000. Triggered one-time alerts do not count. A competitor gives alerts away without limit, so alerts are an acquisition feature, not a paid one.
- **Wording:** Email subject: `AK-47 | Redline (Field-Tested) fell below $30.00`. Body: `Reference price is $29.84, down 3.1% in 24 hours. Lowest ask: $28.90 on {Marketplace}, observed 4 min ago. You set this alert on 16 Dec 2026.` followed by links "View item" and "Manage alerts". Telegram and Discord: `▼ AK-47 | Redline (FT) is $29.84, below your $30.00 alert. Lowest: $28.90 on {Marketplace}. {URL}`. Push title: `Kilowatt Case ▲ +12.4% in 24 hours`. Index: `VEI CS2 100 closed at 1,042.37 (▼ −2.6%). {URL}`. All-time low: `New all-time low: {Variant} closed at $4.12 (previous $4.20 on 3 Nov 2026).` Every message states the source and time (DATA-3) and never gives advice to buy or sell.

### 6.4 Portfolio

Conditional (EVD-3, gate C): the basic import is the inventory value tool of section 5.5; the portfolio specified here (daily tracking, value history, value card) is built only if the inventory test on that tool passes, and otherwise the tool stays a one-off calculator. Evidence supports inventory tracking as a source of sign-ups more than of daily return visits.

- **Stories:** "As Jonas I import my Steam inventory and see its value each morning with the change since yesterday." "As Marta I add holdings by hand with quantity and purchase price to see profit and loss."
- **Model:** a portfolio has a name, an optional linked Steam identifier and holdings (variant, quantity, optional cost per unit, optional purchase date). Linked portfolios re-import daily at 03:00; manual refresh at most once per hour.
- **Valuation:** a snapshot at every daily close: Σ quantity × reference close. Unpriced holdings are listed with "Not priced" and excluded from totals, with the count shown.
- **Page sections:** value tile with 24 hour, 7 day, 30 day change; value chart (history limits of the tier); holdings table: item, quantity, cost, reference price, value, profit and loss, 7 day change, share of portfolio, totals row; allocation by category; CSV export (Plus); value card button.
- **States:** empty (import or add), importing, private inventory, ready, import failed (last good data kept with its date).
- **Limits:** Free 3 portfolios, Plus and Pro unlimited (MON-1, MON-2); 5,000 holdings per portfolio.
- **Value card:** an image (1200 × 630 PNG, drawn on the server) and a public page at `/share/{token}/` (`noindex, nofollow`; section 5 of the decisions file). Off by default; the owner switches it on per portfolio and can revoke it, which returns status 404 at once. The card shows total value, item count, most valuable item, 30 day change, the date and the site address. It shows no Steam name, avatar or identifier unless the owner ticks "Show my Steam name". The token is 22 random characters. The card is a snapshot and does not update.

### 6.5 Weekly email and daily movers

Both emails are conditional on the newsletter sign-up test (gate C; `docs/14-assumptions-evidence-and-validation.md`). The newsletter is kept because it is generated from existing data, not because it is expected to bring many visits. Digest delivery by Telegram or Discord additionally needs those channels to have been built (section 6.3). The movers pages themselves are Phase 1 and unconditional.

- **Weekly email** ("The VEI Weekly", Sunday 18:00 Central European Time): index values and change with one chart; 5 gainers and 5 losers; what changed (updates); one statistic of the week; for subscribers with an account: portfolio change, watchlist movers, alerts triggered. Double opt-in; one-click unsubscribe; a newsletter checkbox (unticked) on alert creation and the inventory result. Subject: `VEI Weekly: CS2 100 at 1,042 (▲ +1.8%), your inventory +$41.20`.
- **Daily movers:** movers pages recalculate hourly; a fixed "Market today" snapshot is taken at the daily close. Opt-in daily digest at 07:00 Central European Time by email, Telegram or Discord with the top 5 gainers and losers and the user's own watchlist movers above 5 percent. It does not count against alert limits. Wording: `Market today: CS2 100 1,042.37 (▲ +0.4%). Top gainer {Variant} ▲ +18.2%. On your watchlist: {Variant} ▼ −6.1%.`

## 7. Phase overview of features

| Feature | Phase |
|---|---|
| "Live" (week 1): Steam fee calculator, a first set of Counter-Strike 2 item pages from the keyless launch sources (MIN-4), float range table, home (static), about, legal, methodology hub. No account, email, payment, advertising or keyed data source is needed (MIN-1, MIN-5) | 0 |
| Item, variant, list, case, collection, class pages, movers, updates, marketplaces, comparisons, indexes, search, articles, glossary, profit and case calculators; second-vertical pilot of 300 to 500 pages (POS-6); demand tests for alerts, inventory tracking, the extension and pricing (gate C) | 1 |
| Accounts with email sign-in (Steam sign-in with the linked portfolio, TECH-11), watchlist, inventory value (basic import), trade-up calculator, statistics pages, press. Conditional on their demand tests (EVD-3, gate C): alerts by email, then alert channels beyond email; portfolio beyond the basic import and the value card; weekly email; daily digest | 2 |
| Pricing and subscriptions at tested prices (conditional on the pricing experiment, MON-2), CSV export, API with a free attributed tier, webhooks, embeds, Google sign-in, advertising; browser extension only if its demand test passed | 3 |
| Full catalogue of the vertical chosen at gate B; further economies in measured order; first translated language only if the German test passes | 4 |
| Remaining economies, currency pages, composite index | 5 |

## 8. Tiers

### 8.1 Tier matrix (MON-1, MON-2)

There is no free trial; a full refund is given on request within 14 days of the first payment (MON-2). All prices and the split of features between tiers are hypotheses (MON-2): comparable data access sells for 120 to 240 dollars a month elsewhere, so Pro may be underpriced and Plus may be too weak. They are tested with the pricing experiment before billing is built, and this matrix is updated with the result.

| Feature | Free | Plus | Pro |
|---|---|---|---|
| Price | 0 | 5.99 euro or 6.99 dollars a month; 49 euro or 59 dollars a year | 24 euro or 29 dollars a month; 228 euro or 279 dollars a year |
| Current prices, comparison tables, all pages | Yes | Yes | Yes |
| All tools | Yes | Yes | Yes |
| All indexes with daily close | Yes | Yes | Yes |
| Price and index history | Up to a year of item and case prices in graphs, 90 days elsewhere; daily points | Full, daily points; hourly points for the last 90 days | As Plus |
| Advertising | Shown | None | None |
| Active alerts | 50 | 500 | 5,000 |
| Alert channels | Email; Telegram, Discord and web push once built (conditional, section 6) | Same | Same plus webhooks |
| Watchlists | 1 with 200 entries | 10 with 500 entries | As Plus |
| Portfolios | 3 | Unlimited | Unlimited |
| Portfolio value history | 90 days | Full | Full |
| Index daily closes as CSV, embeds, monthly open dataset (PROD-6) | Yes, free with attribution | Yes | Yes |
| CSV export (item history, portfolio) | No | Yes, 10 files a day | Yes, 100 files a day |
| Bulk export | No | No | Yes |
| Public API | Free attributed tier (Phase 3) | Same | Commercial access; metered plans above at 49, 199 and 499 euro (59, 229 and 579 dollars) |
| Weekly email, daily digest, value card | Yes | Yes | Yes |

Locked data is never sent in the HTML. Until billing is enabled (Phase 3, feature flag), everyone has Free limits and no upgrade prompt is rendered.

### 8.2 Upgrade prompt locations

Upgrade prompt placements are defined only in section 6.4 of `docs/05-monetisation-plan.md` (PROD-10); this document adds none and repeats none. What this section fixes is the form: there is never a modal on entry and never a prompt that covers content; a prompt is inline, one sentence and one link to `/pricing/`. The limits a prompt refers to are those of section 8.1 (MON-1, MON-2).

## 9. Editorial content model

Content is Markdown with YAML front matter in `/content/` (workstream CNT): `articles/`, `glossary/`, `methodology/`, `marketplaces/`, `updates/`, `statistics/`, `tools/` (explanation text for tool pages), `authors/`.

### 9.1 Front matter

| Field | Applies to | Rule |
|---|---|---|
| `title` | all | At most 60 characters; also the H1 |
| `slug` | all | Lowercase, hyphenated; never changes after publication (URL-5) |
| `description` | all | 120 to 155 characters |
| `type` | all | `article`, `guide`, `glossary`, `methodology`, `marketplace`, `update`, `statistics`, `tool` |
| `status` | all | `draft` or `published` |
| `game` | all | `cs2` or `all` |
| `author`, `reviewer` | all except glossary (author optional) | Slugs from `authors/`; reviewer differs from author when the text was drafted by a machine |
| `published`, `updated` | all | Dates; `updated` changes only on a material change |
| `takeaways` | article, guide, update | Exactly 3 strings |
| `related-tools`, `related-items`, `related-terms` | optional | Lists of slugs; the build fails on an unknown slug |
| `sources` | article, guide, update, statistics | List of title and URL; at least 2 |
| `disclosure` | marketplace, any text with affiliate links | `affiliate` or `none` |
| `machine-assisted` | all | `true` or `false` |
| `term`, `short-definition` | glossary | Definition at most 50 words |
| `marketplace` | marketplace | Slug matching the database |
| `metric`, `changelog` | methodology | Metric key; list of date and change |

### 9.2 Structure, authorship and disclosure

| Type | Length | Structure |
|---|---|---|
| Article | 800 to 1,500 words | Takeaways, answer in the first paragraph, H2 sections phrased as questions where natural, at least one live data embed, sources |
| Guide | 1,500 to 3,000 words | As article plus numbered steps and a table of contents |
| Glossary term | 150 to 350 words | Definition, explanation, example, related terms |
| Methodology | 300 to 800 words | Section 3.19 |
| Marketplace profile text | 400 to 800 words | What it is, fees, payment, strengths, weaknesses, who it suits; no star rating |
| Update page | 300 to 800 words | Section 3.10; published within 6 hours of a release as a short version, expanded within 48 hours |

Rules: every page has a named human author with an author page. Machine-drafted text is allowed only with `machine-assisted: true` and a human reviewer who checks every number against the site's data. Numbers in prose come from data embeds (short codes such as `{{price:ak-47-redline}}`) and are never typed by hand when the site holds them. No investment advice: describe what happened, never say an item "will" rise, and close investing articles with the sentence "This is information, not financial advice." No content promotes gambling, case-opening or skin-betting sites and none links to them (POS-5). Affiliate links carry the label "Affiliate" at the link, pages with them show a one-sentence disclosure above the first such link and link to `/legal/affiliate-disclosure/`, and affiliate status never changes any ordering (MON-5). Corrections are dated at the foot of the page.

### 9.3 First 40 articles, in priority order

1. How Counter-Strike 2 skin prices work
2. Steam Market fees explained: what sellers really receive
3. Counter-Strike 2 case odds: the official drop rates explained
4. Is opening Counter-Strike 2 cases worth it? The expected value of every case
5. How trade-up contracts work in Counter-Strike 2
6. Float values and wear explained
7. Where to sell Counter-Strike 2 skins for real money: fees compared
8. Steam Market or third-party marketplaces: what is the real price difference?
9. How big is the Counter-Strike 2 skin market?
10. How the VEI CS2 100 index is built
11. How to check what your Counter-Strike 2 inventory is worth
12. What is the trade hold and how does it affect prices?
13. Why skin prices fall after a major update
14. The October 2025 trade-up change and the knife price crash, in numbers
15. Cheapest knives in Counter-Strike 2 right now
16. Cheapest gloves in Counter-Strike 2 right now
17. StatTrak or normal: how large is the price premium?
18. Souvenir skins explained
19. Which cases have stopped dropping, and what happened to their prices
20. The weekly drop system and the Armory pass explained
21. How to read spread and liquidity before you buy a skin
22. Buy orders explained: how to pay less than the lowest listing
23. How to cash out skins: methods, fees and risks
24. Common Counter-Strike 2 trading scams and how to avoid them
25. Rarity grades explained: from Consumer to Covert
26. Sticker prices: why Katowice 2014 stickers cost so much
27. Do applied stickers add value to a skin?
28. Pattern-based skins: Case Hardened, Fade and Doppler phases
29. Charms explained: prices and patterns
30. Agents: prices and how they are obtained
31. Best AK-47 skins under 10, 50 and 100 dollars
32. Best AWP skins under 10, 50 and 100 dollars
33. Best M4A4 and M4A1-S skins at every budget
34. Do tournaments move sticker and capsule prices?
35. Counter-Strike 2 skins as an investment: what the data shows
36. Case prices over time: the VEI CS2 Case Index explained
37. How marketplaces differ: peer to peer, bot and order book
38. What is a virtual economy? A plain introduction
39. Why prices differ between marketplaces
40. How we collect prices, and what we refuse to do

### 9.4 First 60 glossary terms, in priority order

1 Float value; 2 Wear (exterior); 3 Factory New; 4 Minimal Wear; 5 Field-Tested; 6 Well-Worn; 7 Battle-Scarred; 8 StatTrak; 9 Souvenir; 10 Case; 11 Case key; 12 Collection; 13 Trade-up contract; 14 Rarity grade; 15 Covert; 16 Classified; 17 Restricted; 18 Mil-Spec; 19 Industrial Grade; 20 Consumer Grade; 21 Rare special item; 22 Contraband; 23 Steam Community Market; 24 Steam Wallet; 25 Steam Market fee; 26 Trade hold; 27 Trade protection; 28 Lowest ask; 29 Buy order (bid); 30 Spread; 31 Liquidity; 32 Reference price; 33 Market capitalisation; 34 Index; 35 Daily close; 36 All-time high; 37 Expected value; 38 Return on investment; 39 Drop rate; 40 Drop pool; 41 Pattern index (paint seed); 42 Finish; 43 Doppler phase; 44 Fade percentage; 45 Case Hardened blue gem; 46 Sticker; 47 Sticker capsule; 48 Charm; 49 Agent; 50 Patch; 51 Music kit; 52 Graffiti; 53 Storage unit; 54 Inspect link; 55 Peer-to-peer marketplace; 56 Cash-out; 57 Arbitrage; 58 Overpay; 59 Armory pass; 60 Virtual economy.

## 10. Out of scope for Phases 0 to 2

- Subscriptions, checkout and every upgrade prompt (Phase 3). The test version of the pricing page without checkout is in scope from Phase 1 (section 3.21).
- Any advertising network, consent platform or Google Analytics tag; every slot stays disabled and takes no space (MON-4, MON-6, MON-7).
- Public API, webhooks, embeds, CSV and bulk export (Phase 3); the browser extension (Phase 3 at the earliest, and only if its demand test passed).
- Google sign-in (Phase 3).
- Games other than Counter-Strike 2, except the second-vertical pilot of 300 to 500 pages in Phase 1 (POS-6); the `/currencies/` pages and the composite index (Phase 5).
- Languages other than English (TECH-12, URL-6); the first translated language comes in Phase 4 only if the German test passes.
- Float checker, inspect and screenshot tools, float database, pattern lookup, sticker craft calculator (section 5.7).
- Facet pages beyond category, weapon and class lists (for example "skins under 10 dollars", colour pages).
- Public user profiles, leaderboards, comments, forums, prediction games, streaks and badges.
- Buying, selling, trading, escrow or any payment between users (POS-2).
- Listings from, links to, or content for gambling, case-opening and skin-betting sites (POS-5), permanently.
- Marketplaces without a permitted data source, including Buff163 and YouPin (DATA-4).
- Native mobile applications.
