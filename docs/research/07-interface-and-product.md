# 07 — Interface and product patterns for virtualeconomyindex.com

Research date: 2026-12-16. Method: live page fetches of the reference sites plus official documentation. The shared web-fetch budget ran out part-way, so some claims rest on prior knowledge and are marked **(U)** = unverified in this session; verify before they become hard requirements. Several reference sites render tables and charts client-side, so their column lists could not be read from HTML (itself a finding: we should server-render and win on crawlability).

## 1. Teardown: above-the-fold order on the main page type

| Site | Main page type | Components in order | Copy |
|---|---|---|---|
| CoinGecko (fetched) | Home table | 1 header: Cryptocurrencies, Exchanges, Learn, Products, Portfolio, log in, language, currency, search. 2 global stats bar: coin count, exchange count, market cap + 24h %, 24h volume, dominance, fear and greed. 3 headline + two stat tiles (market cap, volume). 4 trending and top-gainer panels. 5 tabs (All, Highlights, Categories) + quick-filter chips. 6 table: #, Coin, Price, 1h, 24h, 7d, 30d, 24h Volume, Market Cap, FDV, Last 7 Days sparkline | Global stats bar; chips above table; sparkline as last column; currency selector in header |
| CoinMarketCap (fetched) | Asset page | 1 name, ticker, rank, price, 24h %. 2 chart. 3 statistics list. 4 links block. 5 converter (asset to USD). 6 price performance: 24h low/high, all-time high/low. 7 tags. 8 markets table with filter tabs. 9 news. 10 long "About" text with question headings. 11 similar coins, popular conversions, trending. Breadcrumb is at the bottom | Converter on the asset page; question-headed prose for search; "popular conversions" internal links. Put the breadcrumb at the top instead |
| TradingView (U, not fetched) | Symbol page | Breadcrumb; symbol, exchange, price, change; range buttons 1D 5D 1M 6M YTD 1Y 5Y All; chart; key stats grid; about; news; related symbols | Range-button set; "All" range; a full-screen chart route |
| csgoskins.gg (fetched) | Item page | 1 category nav (Knives, Gloves, Rifles, Pistols, Cases, Stickers). 2 title + Steam / in-game links. 3 variant grid: Normal / StatTrak / Souvenir by wear, each with a price. 4 summary facts (weapon, finish, release date, pattern count, popularity). 5 rarity. 6 wear range bar (0.10 to 0.70). 7 containers, collection, update. 8 supply, drop chance, liquidity score. 9 price statistics: current, 24h/7d/30d/1y change, all-time high/low. 10 offers: tabs Buy/Sell/Trade; rows = marketplace, star rating + review count, offer count, "from" price, View Offer button; sponsored row. 11 price history chart (tabs: price, offers sold, offers). 12 description prose. 13 family and similar skins | Variant grid where each variant is its own URL; liquidity score; wear bar; offers list with offer count. Fix: move offers and chart higher, add breadcrumb, label sponsored rows |
| pricempire.com (fetched) | Home | Header: Market Cap, Compare, Portfolio, Deals, API, Sign in. Category row. Market overview: market cap, top gainers, top losers. Item table with tabs All / Gainers / Losers / Popular / Favorites, 50 rows per page of about 37,500. Trust counters (40+ marketplaces, 10M+ daily updates). Footer link lists | "Market cap of a game" as headline number; tabs on the home table; tools: comparison, portfolio, inventory value, custom indexes |
| prices.runescape.wiki (shell only; table U) | Item table | Dense table: item, buy limit, buy price + age, sell price + age, margin, daily volume, potential profit; favourites; 5-minute refresh | Per-cell "x minutes ago" freshness; margin and tax-aware profit columns |
| ge-tracker (fetched) | Marketing home + app | Hero and trial call to action; feature list; market-watch indexes (9 indexes + general). Pricing: free, premium GBP 2/month, 12 months GBP 20. Paid: unlimited suggested items (free 5), alerts (100 email, 30 SMS a month), API | Cheap single paid tier; alert quota as paywall; named indexes |
| poe.ninja (nav fetched; table U) | Economy table | Game toggle (PoE 1 / PoE 2); league selector; left category rail; table: name, value, 7-day sparkline with % change, listing count | Game toggle in header; sparkline + % in one cell; low-confidence flag on thin data |
| pricecharting.com (fetched) | Product page | Breadcrumb (category > set); title; image; buttons Collection, Wishlist; compare link; price tiles per condition/grade with change; retailer price table with "See It" affiliate links and a commission notice; sold-listings tables (date, title, price) per source; chart | Price tiles per variant; sold-listing evidence; affiliate disclosure next to links |
| steamdb.info (fetched) | App charts | Compact header; tab strip per app; three large stat tiles (now, 24h peak, all-time peak with date); charts; dense key/value tables | Speed, no decoration, dated peaks, key/value tables |
| rolimons (fetched) | Item page | Top tiles: best price, RAP, value, demand, trend; secondary tiles (copies, daily sales, valuation method); charts; owner tables | Qualitative labels (demand, trend) beside numbers; visible "valuation method" |

Cross-site constants: one headline price with a change badge; statistic tiles; a chart with range buttons; a comparison table; long explanatory prose low on the page; heavy internal linking to siblings.

## 2. Component inventory (functional specification, one line each)

1. **Global header** — 56px; logo, game switcher, primary nav (Items, Cases, Marketplaces, Indexes, Tools, Learn), search, currency, theme, account; sticky on desktop, hides on scroll-down on mobile.
2. **Global search** — `<form action="/search" method="get">` works without JavaScript; enhanced to a combobox (ARIA 1.2 pattern) with grouped results (Items, Cases, Collections, Marketplaces, Articles), opens on `/` or Ctrl+K, 150 ms debounce, max 8 results.
3. **Game switcher** — menu of links to `/{game}/`; never a client-only state.
4. **Currency selector** — sets a cookie; server renders in that currency; default USD for crawlers; never changes the URL.
5. **Data table** — real `<table>` with `<caption>`, `<th scope>`; sort through links (`?sort=change_7d&dir=desc`) with `aria-sort`; filters as a GET form; numeric columns right-aligned with tabular figures; sticky header; first column sticky on narrow screens.
6. **Sparkline** — inline SVG rendered on the server, 120x32, one path, 7 or 30 daily points, coloured by direction, `aria-hidden` (the adjacent % cell carries the information).
7. **Price chart** — server renders a static SVG line plus a `<details>` data table; JavaScript upgrades it to an interactive chart; range buttons 7D, 30D, 90D, 1Y, All are links (`?range=90d`); locked ranges show a lock icon.
8. **Marketplace comparison table** — columns: marketplace, lowest ask, highest bid, fee-adjusted net, listings, updated, action; default sort lowest ask; sponsored rows labelled "Sponsored"; outbound links `rel="sponsored nofollow noopener"`.
9. **Statistic tile** — label, value, optional delta and "as of" time; fixed min-height.
10. **Variant selector** — matrix of links (rows Normal / StatTrak / Souvenir, columns five wears) showing each price; current variant `aria-current="page"`.
11. **Breadcrumb** — `<nav aria-label="Breadcrumb">` with BreadcrumbList structured data; top of page.
12. **Related items grid** — 6 to 12 cards (image, name, price, 7d %) under fixed rules: same weapon, same collection, same price band.
13. **Movers list** — top 5 or 10 gainers / losers per window (24h, 7d, 30d) with a minimum-liquidity filter; links to the full movers page.
14. **Index chart** — price chart variant with base-100 value, constituents link, methodology link.
15. **Article layout** — 68-character measure, table of contents, author, published and updated dates, inline data embeds, related tools.
16. **Calculator layout** — inputs left, results right (stacked on mobile); a server-rendered result for default inputs; state in the query string for sharing; explanation and FAQ below.
17. **Glossary term page** — definition in the first 50 words, example, related terms, links to data pages that show the concept.
18. **Pagination** — numbered links, `rel="next/prev"`, 50 rows per page; no infinite scroll on indexable lists.
19. **Empty / error / loading states** — empty explains why and offers a next step; error keeps the layout and offers retry; loading uses skeletons with final dimensions.
20. **Consent banner** — bottom bar, not a full-screen wall; Accept and Reject equally prominent; must not be the largest-paint element.
21. **Advertising slot container** — wrapper with fixed `min-height` per breakpoint, an "Advertisement" label, never collapses; paid tiers render nothing and the layout closes up on the server.
22. **Sign-in dialog** — native `<dialog>`; "Sign in through Steam" first, email magic link second; also a standalone `/sign-in` page.
23. **Watchlist button** — toggle with `aria-pressed`; signed-out click opens the sign-in dialog and completes the action afterwards.
24. **Alert creation form** — item, condition (above, below, % change in window), threshold, channel (email, Discord webhook, web push); prefilled from the current page.
25. **Portfolio table** — item, quantity, cost basis, current value, profit and loss, 7d %, share of portfolio; totals row; CSV export.
26. **Pricing page** — three columns (Free, Plus, Pro), monthly/annual toggle, comparison table, FAQ.
27. **Footer** — link columns per game, tools, company, legal; data sources and methodology; operator company details; Valve non-affiliation statement.

## 3. Page templates

Advertising slot names: **A1** leaderboard under the header (970x250 / 728x90 desktop, 320x100 mobile), **A2** right-rail 300x600 sticky (desktop only), **A3** in-content 300x250 between sections, **A4** mobile bottom anchor 320x50, **A5** after-content. Every slot has reserved height. Never inside tables; never between a headline and its price; none on account, pricing, sign-in or checkout pages.

| Template | Sections in order (data) | Primary call to action | Internal links out | Advertising |
|---|---|---|---|---|
| **Home** | Global stats bar (total market value, 24h volume, index value, items tracked); headline; index chart + movers lists; games row; top-items table (50 rows); tools strip; latest articles | Search or open an item | Games, items, indexes, tools, articles | A1, A3 after table, A5 |
| **Game hub** `/cs2/` | Breadcrumb; game stats tiles (market value, volume, player count, index); index chart; category cards; movers; top table; newest cases; tools; guides | Browse category | Categories, cases, collections, marketplaces, tools | A1, A2, A3 |
| **Item list** `/cs2/rifles/ak-47/` | Breadcrumb; title + 2-sentence intro; filter form (rarity, wear, price band, StatTrak, collection); table: image, name, rarity, price, 24h, 7d, 30d, volume, listings, sparkline; pagination; prose | Open item; add to watchlist | Sibling weapons, collections, parent | A1, A2, A5 |
| **Item detail** | Breadcrumb; title, rarity badge, image; headline price (lowest across marketplaces) + 24h/7d badges + "updated n min ago"; watchlist and alert buttons; variant selector; marketplace comparison table; chart; statistic tiles (30d high/low, all-time high/low, volume, listings, liquidity, supply); wear range bar; found-in (cases, collection, odds); related grid; description + FAQ; methodology link | "View on {cheapest marketplace}" (affiliate), then Watch | Variants, case, collection, weapon list, marketplaces, tools prefilled with this item | A1, A2, A3 between chart and tiles, A5 |
| **Case / container detail** | As item detail to the chart; then expected-value panel (case price + key price, expected value, return %, chance of profit); contents table by rarity tier (item, odds, price range, contribution to expected value); price-versus-expected-value history | "Open the return calculator" | Every content item, collection, similar cases | A1, A2, A3 after contents |
| **Collection** | Breadcrumb; summary tiles (items, total cost, cheapest, most expensive, release date); items by rarity tier; trade-up paths; related collections | Open item | Items, cases, trade-up calculator | A1, A2 |
| **Marketplace profile** | Name, logo, tiles (fees for buyer and seller, payment and cash-out methods, listings tracked, average price versus Steam, founded); fee table; price-competitiveness chart; cheapest-here table; our review; FAQ | "Visit marketplace" (affiliate, disclosed) | Versus pages, fee calculator | A1, A3 |
| **Marketplace versus marketplace** | Verdict summary (3 bullets); side-by-side fee table; price difference on a fixed 100-item basket; payment and cash-out methods; item-level spread table; FAQ | Visit either | Both profiles, arbitrage tool | A1, A3 |
| **Index page** | Value + change; chart; constituents table (weight, price, contribution); methodology summary; download CSV (account); embed code | Download or embed | Constituents, methodology, other indexes | A1, A2 |
| **Movers** | Window tabs as links (24h, 7d, 30d); filters (price floor, liquidity floor, category); gainers and losers tables | Open item; alert on big moves | Items, per-category movers | A1, A3 between tables |
| **Tool** | Title + one-sentence purpose; calculator; worked example; how it works; FAQ; related tools | Calculate, then save or share | Item pages for inputs, glossary | A2, A3 below results; nothing above the calculator on mobile |
| **Article** | Breadcrumb; title, author, dates; key takeaways; body with embeds; sources; related | Related tool or newsletter | 3 to 8 contextual data links | A1, A3 every 4 to 5 paragraphs (max 3), A5 |
| **Glossary** | Term; definition; example; related terms; live example | Related tool | Terms, tools, items | A3, A5 |
| **Search results** | Query echo; type tabs; results table; no-result suggestions. `noindex` | Open result | — | A1 only |
| **Account dashboard** | Portfolio value + chart; watchlist table; alerts; recent triggers; import inventory | Import Steam inventory | Items | None |

## 4. Design system

**Theme.** Dark-first. Every Counter-Strike reference site (csgoskins.gg, pricempire, SteamDB, CSFloat) defaults dark and item renders are produced for dark backgrounds; finance data sites offer both. Ship both from day one through CSS custom properties: `color-scheme: light dark`, default from `prefers-color-scheme`, override through `data-theme` on `<html>`, set by a cookie read on the server so there is no flash. Background `#0d1117`-class dark grey, not pure black; three surface levels.

**Type scale (px):** 12, 13, 14 (table body), 16 (prose body), 18, 20, 24, 30, 36. Line height 1.5 prose, 1.25 headings, table rows 40px (36px compact). Weights 400, 500, 600 only.

**Spacing (px):** 4, 8, 12, 16, 24, 32, 48, 64. Radius 4 / 8. Content max width 1280; prose 680. Breakpoints 640, 768, 1024, 1280.

**Numerals.** `font-variant-numeric: tabular-nums` on every number in tables, tiles and charts; right-align; fixed decimals per column; thousands separators through server-side locale formatting; a real minus sign (U+2212); abbreviations (1.2K, 3.4M) only in tiles, with the full value in `title`.

**Gain and loss.** Never colour alone: always an arrow glyph (▲ ▼) plus a sign. Default green `#16c784`-class / red `#ea3943`-class (the pair CoinMarketCap popularised, **U**), checked to 4.5:1 on both themes. Offer a colour-blind setting that switches to blue `#0072B2` / orange `#D55E00` (Okabe–Ito palette). Do not reverse colours by locale at launch.

**Counter-Strike rarity colours (U — community-standard hex values; confirm against game files):** Consumer `#b0c3d9`, Industrial `#5e98d9`, Mil-Spec `#4b69ff`, Restricted `#8847ff`, Classified `#d32ce6`, Covert `#eb4b4b`, Contraband / rare special `#e4ae39`; StatTrak `#cf6a32`, Souvenir `#ffd700`. Use as a 3px card edge or badge with a text label; several fail contrast as text on dark, so never as the only text colour.

**Chart rules.** One series: brand accent line 1.5px with a 10% area fill; do not colour the whole line by direction. Multi-series: maximum 6, a fixed categorical palette assigned per marketplace and stable across the site. Grid lines at 8% opacity; no 3D, no dual axes; logarithmic toggle only on the "All" range; crosshair tooltip with date, value and source.

**Icons.** Lucide (ISC licence, about 1,500+ icons), Phosphor (MIT, six weights), Heroicons (MIT, about 300, by the Tailwind team) — licences **U** but long-standing. Recommend Lucide, inlined as an SVG sprite on the server; no icon font, no runtime.

**Fonts.** Inter (SIL OFL; variable; has tabular figures and slashed zero), Geist and Geist Mono (SIL OFL), IBM Plex Sans / Mono (SIL OFL), or the system stack (zero bytes, inconsistent numerals across platforms). Licences **U**. Recommend self-hosted Inter variable, Latin subset, WOFF2 (about 30 to 50 KB **U**), `font-display: swap`, preload one file, and a metric-matched fallback (`size-adjust`, `ascent-override`) to avoid layout shift. No Google Fonts hotlink (privacy rulings in the EU and an extra connection).

**CSS.** Tailwind CSS 4 is viable for a server-rendered .NET site: configuration lives in CSS (`@theme`), it emits custom properties, and it requires Chrome 111, Safari 16.4, Firefox 128 or newer (verified in the compatibility documentation). A standalone command-line build without Node exists (**U**). Alternative: plain CSS with custom properties, cascade layers and native nesting. Recommendation: Tailwind 4 with tokens in `@theme`, plus a small set of named component classes (`.table`, `.tile`, `.badge`, `.btn`, `.ad-slot`) so AI agents reuse rather than re-invent utility strings. Budget: at most 30 KB compressed CSS, one file.

**Components without a framework.** Native `<dialog>`, `<details>`, the Popover API and `:has()` cover dialogs, disclosure and menus. For the rest: htmx (about 14 KB compressed, **U**) or Alpine.js (about 15 KB, **U**) for partial updates; Web Awesome / Shoelace (web components, MIT) or Basecoat / daisyUI (class-only on Tailwind) as optional kits. Recommend native elements plus htmx plus roughly ten small hand-written modules; no single-page framework on public pages.

## 5. Performance rules

**Core Web Vitals** (75th percentile, mobile and desktop separately; "good" verified at web.dev): Largest Contentful Paint ≤ 2.5 s (poor > 4.0 s **U**), Interaction to Next Paint ≤ 200 ms (poor > 500 ms **U**), Cumulative Layout Shift ≤ 0.1 (poor > 0.25 **U**).

**Budgets (first-party, compressed):** HTML ≤ 60 KB (item page), CSS ≤ 30 KB, JavaScript ≤ 30 KB on every page plus ≤ 50 KB for the chart loaded only when the chart nears the viewport; total first-party JavaScript ≤ 100 KB. Time to first byte ≤ 200 ms from edge cache. Advertising and consent scripts are outside the budget but must load after first paint, `async`, and only after consent.

**Progressive enhancement.** Every page is complete without JavaScript: table sort, filter, pagination and chart range are links or GET forms; the chart is server SVG; calculators post to the server and return a result page. JavaScript then intercepts for speed.

**Chart libraries:**

| Library | Size (compressed) | Licence | Notes |
|---|---|---|---|
| TradingView Lightweight Charts 5.x | about 35 to 45 KB (**U**; third-party table says ~45) | Apache-2.0 (verified) | Attribution required: NOTICE text plus a link to tradingview.com on a public page; the `attributionLogo` chart option satisfies the link (verified on npm). Canvas, no server rendering. Finance look, time scale and crosshair built in |
| uPlot | about 10 to 20 KB (**U**; README states ~50 KB minified) | MIT (**U**) | Fastest and smallest, canvas, sparse API, no attribution. Agents must build tooltips and range logic |
| Chart.js 4 | about 25 KB tree-shaken to ~70 KB full (**U**) | MIT (**U**) | General purpose, weaker for long time series |
| Apache ECharts | about 100 KB minimal to 300+ KB full | Apache-2.0 (**U**) | Has true server-side SVG rendering; too heavy for item pages |

Recommendation: Lightweight Charts for interactive price and index charts (attribution through `attributionLogo` plus a credits page); sparklines and the no-JavaScript chart drawn as SVG by our own server code (a polyline needs no library). uPlot is the fallback if attribution or size becomes a problem.

**Images.** Item renders stored once at source resolution; served through a content delivery network with on-the-fly resize; AVIF with WebP fallback (transparent backgrounds); widths 64, 128, 256, 512 through `srcset` and `sizes`; explicit `width` and `height` on every `<img>`; `loading="lazy" decoding="async"` except the item hero, which gets `fetchpriority="high"`; one-year immutable cache with hashed URLs. Self-host rather than hotlinking Steam's image hosts (stability, and a terms question for the legal thread).

**Usual failures on advertising-funded sites.** Slots without reserved height (layout shift); slots that collapse when unfilled; late-injected sticky or anchor units; consent banner as the largest-paint element; header-bidding scripts blocking the main thread (interaction delay); web-font swaps; images without dimensions; client-rendered tables. Google's publisher-tag guidance (**U**, fetch blocked) is to reserve space with `min-height` for the largest size likely to serve and not to collapse a slot that usually fills. Rule: lazy-load slots below the fold, cap refresh at 30 s in view, maximum three in-content units per page.

## 6. Accessibility

**WCAG 2.2 AA essentials (U — standard knowledge, not re-fetched):**
- Tables: `<caption>`, `<th scope>`, `aria-sort`, sort controls as links or buttons inside headers; no div grids.
- Charts: `role="img"` with a generated summary ("AK-47 Redline FT: $31.20, up 4.1% over 30 days, range $28.90 to $33.10"), plus a `<details>` data table of the same series.
- Contrast: 4.5:1 text, 3:1 large text, 3:1 for interface components and chart lines against the background; gain and loss not by colour alone (1.4.1).
- Keyboard: everything reachable; skip link; visible focus ring 2px at 3:1; focus not hidden behind the sticky header or anchor advertisement (2.4.11 — set `scroll-padding-top`).
- Target size at least 24x24 CSS px (2.5.8); 44px on mobile primary actions.
- No drag-only interactions (2.5.7): chart zoom needs buttons.
- Accessible authentication (3.3.8): Steam sign-in and magic link pass; no puzzle captchas.
- `prefers-reduced-motion`: disable chart animation and number tickers. Reflow at 320px except data tables, which may scroll. `lang` attribute; live regions for price updates set to `polite` or off.

**European Accessibility Act.** Directive (EU) 2019/882 applies from 28 June 2025; in Denmark it is implemented by Act no. 801 of 7 June 2022 (title seen in search results; text not read). "E-commerce services" — consumer contracts concluded online, which includes selling subscriptions — are in scope. Microenterprises providing services are exempt: fewer than 10 persons **and** annual turnover or balance sheet total not above EUR 2 million (verified through the Irish regulator's guidance on the same directive). A small Danish operator below both limits is therefore exempt today, but loses the exemption on crossing either limit; the free, advertising-funded content is arguably not an e-commerce service at all, while the checkout and account flows are. Recommendation: build to WCAG 2.2 AA from the start (the harmonised standard EN 301 549 currently points at WCAG 2.1 AA, **U**), publish an accessibility statement, and have the legal thread confirm the Danish position. Not legal advice.

## 7. Mobile patterns

- **Audience split.** Semrush estimates for pricempire.com (fetched): about 759K visits in November 2026, bounce 45%, 6.6 pages per visit, 47% direct, 25% Google, and desktop share of 61% to 100% in its top five countries. Skin trading is desktop-heavy because Steam and the game are on desktop. CoinGecko-type sites skew mobile (**U**). Plan for roughly 55 to 70% desktop on tool and item pages and majority mobile on articles and search landings (estimate). Google indexes the mobile rendering, so mobile must contain the same content.
- **Tables.** Keep real tables. Under 768px: show priority columns only (name with image, price, one change column, sparkline), the rest behind a "Columns" control; the wrapper scrolls horizontally with the first column sticky and an edge shadow. No card conversion for ranking tables. Card view only for watchlist and portfolio.
- **Comparison table on mobile:** marketplace, price, button; fee-adjusted and listings on a second line.
- **Header:** logo, a search field that fills the remaining width, menu button. Search-first.
- **Bottom navigation** (signed-in or installed app only): Home, Search, Watchlist, Tools, Account; 56px; must not coexist with an anchor advertisement — choose one per page.
- Chart 240px tall, range buttons in a horizontally scrolling row, tooltip pinned above the chart.

## 8. Trust and conversion

- **Freshness:** every price carries `<time datetime>` with relative text ("updated 4 min ago"); rows older than a set threshold are marked stale and greyed.
- **Source attribution:** each price names its marketplace; aggregates state the method ("median of lowest asks across 12 marketplaces"); thin data carries a low-confidence badge (poe.ninja and rolimons both expose valuation confidence).
- **Methodology:** `/methodology/` hub with one page per metric (price, index, expected value, liquidity score); a "How we calculate this" link beside every derived number; a public changelog and a corrections policy; named authors with profiles; operator company details in the footer; affiliate disclosure beside outbound buttons (the pricecharting pattern).
- **Sign-up prompts:** no modal on entry from search. Google's guidance (**U**, fetch blocked) penalises interstitials that cover content on arrival and tolerates legally required dialogs and reasonably sized banners. Use inline prompts at the point of intent (clicking Watch or Alert, a locked chart range, the eleventh watchlist item) and a single dismissible in-flow banner.
- **Soft paywall by depth:** all current prices, comparison tables, tools and 90 days of history free and crawlable; paid: full history, intraday resolution, CSV and API, more alerts, portfolio analytics, no advertising. Locked content is not sent in the HTML; the lock shows a blurred static placeholder with one sentence and a button.
- **Pricing page:** three tiers; the reference point is ge-tracker at GBP 2 a month / GBP 20 a year, so the consumer tier should sit near EUR 4 to 6 a month and the Pro / API tier near EUR 15 to 25 (proposal, to be tested); annual discount "2 months free"; feature comparison table; FAQ; no trial that needs a card.
- **Onboarding:** (1) Sign in through Steam (OpenID; we receive only the public SteamID — say so on the button). (2) Import the public inventory, show its total value immediately. (3) Suggest watchlist entries from the top five holdings. (4) Offer one prefilled alert. Private inventories get instructions. Inventory fetching is rate-limited by Steam (**U**) and needs a queue and cache.

## 9. Free tools

| Tool | Demand (judgement, not measured) | Needs game coordinator? | Difficulty |
|---|---|---|---|
| Steam inventory value calculator | Highest; the main acquisition tool on pricempire, csgoskins.gg, SteamDB | No — public inventory endpoint; rate limits | Medium |
| Case return / expected value | Very high, spikes at every case release | No — static odds and prices | Easy |
| Trade-up contract calculator | Very high, repeat use; includes the 2025 rule letting five Covert items trade up to a knife or gloves (**U**) | No for the mathematics (output float = average input float mapped into the output range, **U**); only if reading floats of a user's own items | Medium |
| Steam Market fee calculator | High, evergreen (5% Steam + 10% game fee, minimum $0.01 each, **U**) | No | Easy |
| Marketplace profit / arbitrage calculator | High, monetises through affiliates | No | Easy to medium |
| Wear / float range reference | Medium, long-tail search | No — static | Easy |
| Pattern lookup (Case Hardened blue %, Fade %, Doppler phase) | Medium-high for specific items | No for the seed-to-pattern table (static, 0 to 1000 seeds); yes to read an item's seed | Medium; needs a licensed or self-generated pattern data set |
| Sticker / craft price calculator | Medium | No for price sums; yes to read applied stickers | Medium |
| Game-currency to money converter | Medium for Counter-Strike; high for later games (gold, Robux) | No | Easy |
| Float checker by inspect link | High | **Yes** — a pool of Steam accounts that own the game querying the coordinator; reported outages in early 2026 broke CSFloat, Skinport and others (single source, csboard.com); terms and ban risk | Hard — defer |
| Screenshot / 3D inspect | High | **Yes**, plus a render farm | Very hard — link out |
| Float database / rarest floats | Medium | **Yes**, at scale | Very hard — defer |

Launch set: fee calculator, case return, wear ranges, profit calculator, then inventory value, then trade-up. One reported change to check: some 2026 guides describe inspect links that embed item data directly, which may remove the coordinator need for some lookups (**U**, could not fetch).

## 10. Recommended information architecture

```
/                                         home (all games)
/search?q=                                noindex
/{game}/                                  game hub            /cs2/
/{game}/{category}/                       item list           /cs2/rifles/
/{game}/{category}/{weapon}/              item list           /cs2/rifles/ak-47/
/{game}/items/{item}/                     item (canonical)    /cs2/items/ak-47-redline/
/{game}/items/{item}/{variant}/           variant             /cs2/items/ak-47-redline/stattrak-field-tested/
/{game}/cases/                            list
/{game}/cases/{case}/                     container detail with expected value
/{game}/collections/  /{collection}/
/{game}/stickers/ /agents/ /charms/ ...   further item classes, same templates
/{game}/movers/{gainers|losers}/          ?window=24h|7d|30d
/{game}/tools/                            /cs2/tools/trade-up-calculator/
                                          /cs2/tools/case-roi/, /steam-fee-calculator/,
                                          /inventory-value/, /float-ranges/, /profit-calculator/
/{game}/patterns/{finish}/                /cs2/patterns/case-hardened/
/marketplaces/                            cross-game list
/marketplaces/{marketplace}/              profile
/marketplaces/{a}-vs-{b}/                 comparison (alphabetical order canonical)
/indexes/                                 list
/indexes/{index}/                         /indexes/cs2-100/
/tools/                                   cross-game tools hub
/learn/                                   articles hub
/learn/{slug}/                            article
/glossary/  /glossary/{term}/
/methodology/  /methodology/{metric}/
/pricing/  /about/  /authors/{name}/  /contact/
/legal/{privacy|terms|cookies|accessibility|affiliate-disclosure}/
/account/...                              noindex: dashboard, watchlist, alerts, portfolio, settings
/api/  /api/docs/
another application on its own subdomain, linked from /cs2/tools/
```

Rules: lowercase hyphenated slugs with a trailing slash; one canonical per variant; sort, filter and currency parameters canonicalise to the bare URL; range and pagination parameters self-canonicalise only for `page`; breadcrumbs mirror the path; every item page is reachable within three clicks of the game hub; new games reuse the same templates under `/{game}/`.

## Sources

Fetched this session:
- https://www.coingecko.com/
- https://coinmarketcap.com/currencies/bitcoin/
- https://csgoskins.gg/items/ak-47-redline
- https://pricempire.com/
- https://www.semrush.com/website/pricempire.com/overview/
- https://prices.runescape.wiki/osrs/ (shell only)
- https://www.ge-tracker.com/ and https://www.ge-tracker.com/pricing
- https://poe.ninja/economy (navigation only)
- https://www.pricecharting.com/game/pokemon-base-set/charizard-4
- https://steamdb.info/app/730/charts/
- https://www.rolimons.com/item/1365767
- https://tradingview.github.io/lightweight-charts/docs
- https://www.npmjs.com/package/lightweight-charts
- https://chartts.pages.dev/blog/best-lightweight-chart-libraries (third-party size table)
- https://web.dev/articles/vitals
- https://tailwindcss.com/docs/compatibility
- https://www.ccpc.ie/business/enforcement/accessibility/european-accessibility-act-guidelines-for-microenterprises/
- https://csboard.com/en/blog/cs2-inspect-link-crisis (single, interested source)

Found but not read (fetch budget exhausted) — read before relying on the related claims:
- https://developers.google.com/publisher-tag/guides/minimize-layout-shift
- https://developers.google.com/search/docs/appearance/avoid-intrusive-interstitials
- https://www.taylorwessing.com/en/interface/2025/accessibility/key-eu-accessibility-act-exemptions-and-the-challenges-they-pose
- https://www.retsinformation.dk/eli/lta/2022/801/pdf (Danish accessibility act)
- https://erhvervsstyrelsen.dk/vejledning-tilgaengelighedskrav-til-produkter-og-tjenester
- https://www.tradingview.com/blog/en/tradingview-lightweight-charts-version-5-50837
- https://leeoniya.github.io/uPlot
- https://csmarketcap.com/es/blog/tips-for-beginners/how-to-get-a-cs2-inspect-link-every-method-2026
- https://github.com/csfloat/inspect
