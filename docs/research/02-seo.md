# 02 - SEO playbook for virtualeconomyindex.com

Research date: 2026-12-16. Scope: organic search and AI search strategy for a new-domain data site with 50,000 to 500,000 programmatic pages plus editorial.

## How to read this report

Every claim carries an evidence tag:

- **[V]** Verified: I read the source page during this research session.
- **[T]** Title-level: a search result headline from a credible source states it, but I could not open the page (the session's web-fetch budget ran out part-way through). Treat as probably right; confirm before relying on details.
- **[K]** Prior knowledge: stable, long-standing documentation I know from before, not re-opened today.
- **[U]** Unverified heuristic: practitioner judgement with no primary source. Treat as a starting value to tune.

Gaps caused by the fetch budget are listed in section 9.

---

## 1. Google policy landscape for programmatic sites

### 1.1 What the policies say

- **Scaled content abuse** (spam policy since March 2024) covers pages generated at scale "primarily to manipulate rankings" regardless of whether a human, a script or AI made them. Templates are not the offence; pages with no added value are. [K]
- Google's 2026 guide on generative AI features repeats the warning: mass-producing pages to target query variations "may violate the scaled content abuse policy". It also says AI features run on the same core ranking and quality systems, so a page must be indexed and snippet-eligible to appear in AI Overviews or AI Mode. [V]
- **Helpful content signals** have been part of core ranking since March 2024. There is no separate system to recover from; classification is partly site-wide, so a large mass of weak pages drags down the strong ones. [K]
- **Site reputation abuse** targets third-party content hosted to exploit a host's ranking signals. It does not apply to first-party data pages. It would apply if we rented out sections (for example a sponsored casino or coupon directory). In August 2026 Google stopped enforcing site reputation manual actions in the European Economic Area. [T] Do not treat that as permission; algorithmic handling and the rest of the world are unchanged.
- **Thin affiliation, doorway and scraping** policies are the ones most likely to be applied to a price aggregator: pages that only restate marketplace data and link out with affiliate links. [V, via the case studies below]

### 1.2 The 2026 update calendar

2026 was unusually active: [V, HackerNoon timeline]

| Date (2026) | Update | Duration |
|---|---|---|
| 5 Feb | Discover core update | to 27 Feb |
| 24 Mar | March spam update | 19.5 hours |
| 27 Mar | March core update | to 8 Apr |
| 21 May | May core update | about 12 days |
| 24 Jun | June spam update | 2 days |
| 18 Aug | August spam update | to 21 Aug |
| 24 Sep | September spam update | to 8 Oct |
| 10 Nov | November core update | to 24 Nov |
| 8 Dec | December spam update | rolling out now |
| pending | December core update (pre-announced; long, complex queries and personalisation) | not confirmed started |

Five spam updates and four or five core updates in one year means a new site will be re-evaluated roughly every six to eight weeks. Plan for it.

### 1.3 Lessons from sites that were hit

Glenn Gabe's case studies of the August 2026 spam update are the most relevant evidence. All four were content cases, not link cases: [V]

1. A programmatic site scaled across countries with AI text on the same pages lost rankings for more than 200,000 queries.
2. A thin affiliate site with programmatically built category and product pages scraped from Amazon, linking out with affiliate links, lost more than 14,000 queries. This is the closest analogue to a naive skin-price aggregator.
3. A site with more than 1.5 million indexed URLs, about 85% of them programmatic and offering "little beyond a photo and information found elsewhere", was hit across the whole domain, including its human-written sections.
4. A site scaled to more than 250,000 URLs in a risky niche lost about 25,000 queries.

Other measured effects:

- Drops carried through to AI Overviews, AI Mode and ChatGPT answers grounded in Google results. [V]
- After the March 2026 spam update, 82% of roughly 302,000 domains that fell out of the top 100 had not returned after the following core update (SE Ranking, 100,000 keywords). [V] Spam demotions are close to permanent on the timescale of a start-up.
- The March 2026 core update was volatile: 24.1% of top-10 pages left the top 100; 29.7% of new top-3 URLs came from outside the top 20. [V] Volatility cuts both ways and is the opening for a new entrant.

### 1.4 What makes a data page count as valuable

Rules for every programmatic template, derived from the above:

1. **Own data, not restated data.** Each item page must show something no marketplace shows: a cross-market index price we compute, spread between markets, historical series we store, liquidity and volume metrics, supply counts, percentile rank within its collection, fee-adjusted net proceeds. [U, but directly implied by cases 2 and 3]
2. **Visible freshness.** A "last updated" timestamp in the HTML that matches the sitemap `lastmod` and the structured data. Prices that actually change between crawls.
3. **Interactivity that needs the page.** Charts with range selection, wear and variant switchers, calculators pre-filled for the item. These produce the engagement that separates a tool from a doorway.
4. **Unique text only where there is something to say.** No AI-spun paragraph per item. A short generated factual summary built from the item's own numbers is fine ("up 12% in 30 days, cheapest on market X"); boilerplate prose is not.
5. **A page must pass the standalone test:** would a trader bookmark this page? If the honest answer is no, do not index it.
6. **Index eligibility gate.** A page is indexable only if it has a minimum data payload: at least 30 days of price history, at least 2 markets or 1 market plus volume, and at least 1 inbound internal link from a hub. Everything else is `noindex` or not generated. [U]
7. **No third-party rented sections,** no sponsored directories, and affiliate links carry `rel="sponsored"`.

### 1.5 "Crawled, currently not indexed" on new domains

- "Discovered, currently not indexed" means Google knows the URL but has not spent a crawl on it: a crawl-demand problem (low site authority, too many URLs at once). "Crawled, currently not indexed" means it fetched the page and declined it: a quality or duplication judgement. [K]
- Google's crawl-budget guide lists "many URLs classified as Discovered, currently not indexed" as one of the three situations in which crawl budget matters, alongside 1 million+ pages changing weekly or 10,000+ pages changing daily. We are in the second and third groups from day one. [V]
- Several 2026 practitioner post-mortems report single-digit indexation on new domains that launched tens of thousands of pages at once (one titled "Google only indexed 2% of my 100,000 page site", another "8,000 programmatic pages, Google indexed zero"). [T] The consistent story is that volume without authority does not get indexed.

---

## 2. New-domain reality

### 2.1 Time to rank

- Domains under one year old held 0.5% to 0.7% of top-10 positions in SE Ranking's 2026 data; the median top-10 domain was about 17 years old and 57% were 15+ years old. [V]
- A separate SE Ranking study is headlined "only 2% of young domains reach the top 10". [T]
- Ahrefs' re-run of its time-to-rank study found under 2% of new pages reach the top 10 within a year (5.7% in the 2017 original). [K]
- There is no official "sandbox", but the behaviour is real: a new domain lacks the link and engagement signals Google uses to trust it. [K]

Planning assumptions: [U]

| Period | Expect |
|---|---|
| Month 0 to 1 | Indexing of the core few hundred pages; impressions only on brand and ultra-long-tail |
| Month 2 to 4 | Long-tail item queries at positions 8 to 30; first tool pages ranking for low-difficulty terms |
| Month 4 to 9 | Meaningful long-tail traffic if indexation holds; head terms still out of reach |
| Month 9 to 18 | Head terms ("cs2 skin prices") become contestable only with real links and brand search |

### 2.2 Publishing velocity

Google publishes no safe number. The rule that works is to gate releases on measured indexation, not on the calendar. [U]

| Cohort | Size | Content | Gate to release the next cohort |
|---|---|---|---|
| 0 (launch) | 200 to 500 | Home, hubs, tools, top items by demand, 10 to 20 editorial pieces | 80% indexed within 21 days |
| 1 | +1,000 to 2,000 | All CS2 cases, collections, top 1,000 skins | 70% indexed within 28 days |
| 2 | +5,000 | Rest of CS2 skins (one page per skin, not per wear) | 60% indexed, "crawled, not indexed" under 20% |
| 3+ | Double each cohort, at most every 2 to 4 weeks | Stickers, agents, charms, next game | Same thresholds |

Stop rules: if the indexed share of a cohort is under 50% after 30 days, or "crawled, currently not indexed" exceeds 30% of submitted URLs, stop publishing and improve the template or prune. Never release more than doubles the indexed base in one step.

Realistic first-year indexable total: 20,000 to 50,000 pages, not 500,000. Reaching six figures should be a year-two goal driven by adding games, not by multiplying variants.

### 2.3 Page-count discipline

- **One URL per skin**, with wear tiers, StatTrak and Souvenir as on-page sections or tabs. Do not create a URL per wear tier unless that variant has its own search demand (knives and high-value skins sometimes do). This alone is the difference between about 2,000 strong pages and about 25,000 thin ones.
- No indexable pages for filter combinations, sort orders, currencies or time ranges.
- Cross-product pages (item x market, item x currency, item x country) are the classic scaled-content pattern. Avoid.

### 2.4 Crawl budget

From Google's guide: [V]

- Crawl capacity rises with consistently fast responses and falls on 5xx and 429 responses.
- Crawl demand depends on perceived inventory, popularity and staleness. Inventory is the factor we control.
- Serve `304 Not Modified` to `If-Modified-Since` and `If-None-Match`.
- Use 404 or 410 for permanently removed pages; soft 404s waste budget.
- `noindex` does not save crawl budget (Google still fetches the page); robots.txt does.
- Keep sitemaps current with `lastmod`.

Targets: server response under 200 ms at the origin for Googlebot, under 800 ms time to first byte at the 75th percentile for users [K], zero 5xx in crawl stats.

---

## 3. Technical requirements

### 3.1 Rendering

- All indexable content, including the current price, key statistics, tables and internal links, must be in the initial HTML response. Use static generation with incremental regeneration or server-side rendering. [K]
- Google can render JavaScript but queues it; most AI crawlers (GPTBot, ClaudeBot, PerplexityBot) do not execute JavaScript at all (Vercel crawler study; 2026 coverage headlined "JavaScript links and pages invisible to AI search"). [K, T]
- Charts may hydrate client-side, but ship a server-rendered summary table of the same data (for example 7, 30, 90, 365-day values) so the numbers exist as text.
- Links must be real `<a href>` elements. No click handlers for navigation.

### 3.2 Core Web Vitals (unchanged in 2026)

Good thresholds, measured at the 75th percentile of field data: **LCP 2.5 s or less, INP 200 ms or less, CLS 0.1 or less.** A 2026 claim that LCP tightened to 2.0 s is false. [V, secondary source citing Google's August 2026 documentation; K]

Ad-specific rules: reserve fixed dimensions for every ad slot (CLS), lazy-load below-the-fold ads, load ad scripts after first paint, no interstitials on entry from search. Internal build targets: LCP under 1.8 s, INP under 150 ms, CLS under 0.05. [U]

### 3.3 URL design

- Lowercase, hyphenated, stable, no IDs that can change, no trailing-slash ambiguity (pick one, 301 the other).
- Pattern: `/{game}/{category}/{item-slug}`, for example `/cs2/skins/ak-47-redline`, `/cs2/cases/kilowatt-case`, `/cs2/collections/...`, `/tools/trade-up-calculator`, `/compare/csfloat-vs-skinport`, `/glossary/float-value`, `/research/...`.
- Never change a slug after launch. Store a redirect table from day one.
- Keep the main site on the root domain in subfolders. Subdomains do not reliably inherit authority. [K] (Note for planning: a tool on its own subdomain is treated more like a separate site.)

### 3.4 Canonicals, parameters, pagination, facets

- Every indexable page has a self-referencing absolute canonical. Variant views (`?wear=`, `?currency=`, `?range=`) canonicalise to the base URL. [K]
- Pagination: each page in a series is self-canonical, linked with plain `<a>` links; `rel=prev/next` is no longer used by Google. Never canonicalise page 2+ to page 1. Prefer hub pages that list all children across a small number of pages (for example 100 per page). [K]
- Faceted navigation, from Google's guide: [V]
  - If filter URLs do not need to be in search, block them in robots.txt or put filter state in the URL fragment (`#`), which Google ignores.
  - `rel=canonical` and `nofollow` on filters are weaker, slower signals.
  - If some filters are indexable, use `&`-separated parameters, a fixed parameter order, no duplicate filters, and return **404 for empty or nonsensical combinations**.
- Rule: promote a filter to an indexable page only when it has search demand and its own curated path (for example `/cs2/skins/ak-47`, `/cs2/skins/under-10-dollars`). Everything else stays in the fragment.

### 3.5 Sitemaps

- Limits: 50,000 URLs and 50 MB uncompressed per file; a sitemap index may reference 50,000 sitemaps. [K]
- Design: one index at `/sitemap.xml`; child sitemaps split by game and type, 10,000 URLs each (smaller files make Search Console's per-sitemap indexing report useful): `/sitemaps/cs2-skins-1.xml`, `/sitemaps/cs2-cases.xml`, `/sitemaps/editorial.xml`, `/sitemaps/tools.xml`. Keep URLs in a stable file so per-file coverage is comparable over time.
- Add a **cohort sitemap** per release so each cohort's indexation rate can be read directly.
- `lastmod`: Google uses it only if it is consistently accurate. Set it when the meaningful content changes, not on every regeneration. For price pages, update at most daily and only when data changed. `priority` and `changefreq` are ignored by Google. [K]
- Only canonical, indexable, 200-status URLs in sitemaps. Reference the index in robots.txt and submit it in Search Console and Bing Webmaster Tools. Google's sitemap ping endpoint was retired in 2023. [K]

### 3.6 IndexNow

- Supported by Bing, Yandex, Naver, Seznam.cz, Yep and Amazon; one submission to `api.indexnow.org` is shared with all. Up to 10,000 URLs per POST. Key file of 8 to 128 characters at the site root. **Google does not participate.** [V]
- Use it on publish, on material price-page updates (cap to once per URL per day), and on removal. It matters more than its search share suggests because Bing's index feeds Copilot and is used by ChatGPT search. [K]
- Do not use Google's Indexing API; it is restricted to job postings and livestreams. [K]

### 3.7 robots.txt and HTTP caching

- Disallow: internal search results, API endpoints, filter parameters, account pages, embed widget URLs. Allow CSS and JS. List the sitemap.
- Caching: `Cache-Control: public, s-maxage=300, stale-while-revalidate=86400` on item pages at the CDN; strong `ETag` and `Last-Modified`; honour conditional requests with 304. Immutable hashed assets cached for one year. [U for the exact values]
- Return 503 with `Retry-After` during maintenance, never 200 with an error page.

### 3.8 Items that disappear

Virtual items almost never vanish; they stop being listed. Rules: [U, consistent with Google's 404 guidance]

- Item delisted or untradable: keep the page at 200 with its history and a clear status. Historical price data is the value.
- Item renamed or merged: 301 to the new URL, permanently.
- Page created in error or never had data: 410, and remove from the sitemap.
- Never 302 or 301 dead pages to the home page or a category (treated as soft 404).

### 3.9 Internationalisation

Evidence on where the audience is (Semrush estimates, October and November 2026): [V]

| Site | Top countries by share of visits |
|---|---|
| csfloat.com | US 26.4%, Germany 9.2%, Poland 7.8%, Turkey 4.8%, UK 4.6% |
| pricempire.com | US 40.6%, Germany 6.7%, Brazil 4.8%, UK 4.4%, Poland 4.2% |
| tradeupspy.com | US 52.8%, Poland 4.2%, Germany 4.2%, UK 3.3%, Brazil 2.6% |
| poe.ninja | US 24.9%, Russia 8.9%, South Korea 7.1%, Japan 5.8%, Brazil 5.3% |
| rolimons.com | US 40.9%, Brazil 6.7%, UK 5.3%, Germany 4.4%, Canada 4.3% |

Caveats: these tools undercount Russia and China, where users search on Yandex and Baidu and use local platforms (Buff, Steam China). CS2 has very large Russian and Chinese player bases. [K]

Recommended order: [U]

1. **English** only for the first 6 months. Splitting a new domain's crawl budget across languages multiplies the indexation problem.
2. **German, Polish, Portuguese (Brazil), Turkish**: proven demand on Google, less competition than English.
3. **Russian**: large audience; requires Yandex Webmaster and IndexNow; monetisation and payment constraints apply.
4. **Spanish**: wide but lower value per visit.
5. **Chinese**: Baidu requires local hosting and licensing to rank well; defer.
6. **Danish**: negligible search volume for this niche; do only for brand reasons.

Translation rules:

- Translate templates, UI, unit labels and editorial by human-reviewed translation. Item names stay in English (that is what users search) with the localised name as secondary text where Valve provides one.
- A translated page whose only difference is a few UI strings is a near-duplicate. Localise currency default, local market availability and the summary text so the page is materially different.
- Subfolders: `/de/`, `/pl/`, `/pt-br/`, `/tr/`, `/ru/`. hreflang must be reciprocal, self-referencing, include `x-default`, and for this many URLs should live in the XML sitemaps rather than the HTML head. [K]
- No IP-based redirects. Suggest the language with a banner.
- Launch a language only when the English version of the same page set is 70% indexed.

---

## 4. Structured data in 2026

### 4.1 What still exists

Google's search gallery lists 25 supported features as of today: Article, Breadcrumb, Carousel, Course list, Dataset, Discussion forum, Education Q&A, Employer aggregate rating, Event, Image metadata, Job posting, Local business, Math solver, Movie, Organization, Product, Profile page, Q&A, Recipe, Review snippet, Software app, Speakable, Subscription and paywalled content, Vacation rental, Video. [V]

### 4.2 Retired

- **FAQ rich results: gone as of 7 May 2026.** Search Console reporting removed June 2026, API support August 2026. Google says the markup is harmless to keep. [V]
- HowTo rich results (2023), sitelinks search box (November 2024). [K]
- June 2025: Book actions, Course info, Claim review (fact check), Estimated salary, Learning video, Special announcement, Vehicle listing. [K; the blog post exists but I could not read its body today]
- Late 2025: Practice problems and others; headlines say Dataset markup was also "phased out" of main Search results. [T] Dataset remains in the gallery because it feeds Google Dataset Search. [V]

### 4.3 Recommendations per type

| Type | Use on | 2026 status and rule |
|---|---|---|
| `Product` + `AggregateOffer` | Item pages | **Allowed and the right fit.** Product snippets are for single-product pages, including pages that do not sell the product. `AggregateOffer` represents offers from multiple merchants; requires `lowPrice` and `priceCurrency` (add `highPrice`, `offerCount`). Nothing in the rules excludes digital or virtual goods. [V] |
| `Product` + `Offer` | Only if showing one specific offer | Needed for price-drop annotations, which `AggregateOffer` does not get. [V] |
| `BreadcrumbList` | Every page | Still supported; mirrors the URL hierarchy. [V] |
| `Article` / `NewsArticle` | Editorial, research | Supported; include `author`, `datePublished`, `dateModified`. [V] |
| `Organization` | Home page | Supported; logo, `sameAs`, contact. [V] |
| `WebSite` | Home page | Site name only; no search box feature. [K] |
| `Dataset` | Research and downloadable data pages | No main-search rich result; gets Dataset Search inclusion and helps data journalists find us. Low cost, do it. [V, T] |
| `VideoObject` | Pages where video is the main content | Supported; video must be the primary content to get a video result. [V, K] |
| `SoftwareApplication` | Tool pages | Supported; only use with genuine ratings. [V] |
| `FAQPage` | Optional | No rich result. Keep visible Q&A content for users and AI answers; markup optional. [V] |

Product markup constraints that affect design: [V]

- **One currency per URL.** Mark up USD on the canonical URL; a client-side currency switcher must not change the markup.
- `name` plus one of `offers`, `review`, `aggregateRating` is required; `offers` alone can raise a warning but is valid.
- Do not invent ratings or reviews. No self-serving review markup.
- **Risk: the product snippet policy excludes "gambling-related products".** Weapon cases and case-opening content may be read as gambling-adjacent. Skins themselves should be fine; apply Product markup to cases only after testing on a small batch, and never to case-opening simulators or odds pages.
- Rich results are never guaranteed, and new domains often wait months before Google shows them. [K]

---

## 5. AI search

### 5.1 Effect on clicks

- Ahrefs (300,000 keywords, December 2025 data): an AI Overview correlates with **58% lower click-through for position 1** (up from 34.5% in April 2025). Position-1 CTR on AI Overview keywords fell from 7.3% to 1.6% in two years. Even informational keywords without an overview fell from 7.6% to 3.9%. [V]
- Seer Interactive (53 brands, 5.47 million queries): organic CTR 3.82% without an overview versus 2.36% with one (February 2026). When cited in the overview CTR was about double the uncited rate (2025 informational average 2.07% cited, 0.94% uncited, 3.35% no overview). [V]
- Overview prevalence by intent: **informational 36%, commercial 8%, transactional 5%.** By format: **"X vs Y" comparisons 95.4%**, question-format 85.9%, single-word 27.3%. [V]

### 5.2 What this means for the page mix

| Query class | Example | AI answer risk | Priority |
|---|---|---|---|
| Navigational and brand | "csfloat", "rolimons" | Low | Build the brand; this is where competitors' traffic actually is |
| Tools and calculators | "trade up calculator" | Low: needs interaction | Highest |
| Live price lookups | "ak-47 redline price" | Low to medium: value changes hourly, user wants chart and markets | Highest, at scale |
| Personal data | "steam inventory value" | Low: needs login or input | High |
| Comparisons | "csfloat vs skinport" | Very high (95%) | Do for citations and links, not clicks |
| Definitions and how-to | "what is float value" | High | Short glossary pages, written to be cited |
| Opinion and investing | "best cases to invest" | Medium to high | Data-led, dated, original charts |

### 5.3 Getting cited

- Google's own guide: AI features use the normal index and ranking; "AEO" and "GEO" are SEO. It explicitly says llms.txt, special markup, content chunking and rewriting for AI are **not used or not needed**, and that seeking inauthentic mentions is treated as spam. What helps: non-commodity content, first-hand data, accurate and current facts, clear headings, crawlable pages. [V]
- Ahrefs headline: only 12% of URLs cited by AI assistants rank in Google's top 10 for the same prompt. [T] Assistants fan out into many sub-queries, so specific, factual long-tail pages get cited even when they do not rank for the head term.
- Practical rules: [U]
  1. Put the answer in the first 100 words as plain text with a number and a date ("As of 16 Dec 2026 the median price is ...").
  2. Publish methodology pages; assistants and journalists cite sources that explain how numbers are produced.
  3. Maintain a `/statistics` page per game with dated, quotable figures.
  4. Be indexed in Bing (Copilot, and a source for ChatGPT search) and Google (Gemini, AI Overviews, and reportedly ChatGPT grounding [V via GSQI]).
  5. Earn mentions on Reddit, YouTube and Steam community guides, which assistants cite heavily. [K]

### 5.4 Size of the prize today

AI referrals to comparable sites are tiny: ChatGPT sent about 0.06% of csfloat.com's visits, 0.09% of pricempire.com's, 0.16% of rolimons.com's, and under 0.03% of pricecharting.com's. [V] Do not allocate build time to AI-specific features in year one beyond the hygiene below.

### 5.5 llms.txt and AI crawlers

- llms.txt: Ahrefs' May 2026 study of 137,000 domains found 28% publish one and **97% of those files received zero requests**; retrieval bots made up 1.1% of requests. Google does not use it. Conclusion: optional, a 30-minute task at most, and keep it free of anything instruction-like. [V]
- Crawler policy: **allow search and retrieval bots** (OAI-SearchBot, ChatGPT-User, PerplexityBot, Perplexity-User, Claude-SearchBot, Claude-User, Bingbot, Googlebot). Decide training bots (GPTBot, ClaudeBot, Google-Extended, CCBot, Applebot-Extended) as a business matter: allowing them increases the chance of being a known source; blocking them protects the paid data product. Google-Extended does not affect Search ranking or AI Overviews. [K]
- Recommended split: allow everything on public pages; protect the paid dataset by authentication and rate limits, not robots.txt. Rate-limit by verified user agent and IP range so crawlers cannot take the origin down.

---

## 6. Keyword demand

### 6.1 Verified figures

United States monthly search volume from Semrush public site-overview pages (October and November 2026). [V] Global volume is typically 3 to 5 times the US figure for gaming terms. [U]

| Query | US volume / month | Who ranks |
|---|---|---|
| pricecharting | 165,000 | pricecharting.com #1 |
| poe ninja | 135,000 | poe.ninja |
| csfloat | 110,000 | csfloat.com #1 |
| rolimons | 90,500 | rolimons.com #1 |
| ascended heroes etb (a Pokemon product) | 90,500 | pricecharting.com #2 |
| mega charizard x ex (a card) | 74,000 | pricecharting.com #2 |
| poeninja | 60,500 | poe.ninja #1 |
| cs float | 33,100 | csfloat.com #1 |
| floatdb | 12,100 | csfloat.com #1 |
| trade up calculator | 6,600 | tradeupspy.com #2 |
| price empire cs | 5,400 | pricempire.com #1 |
| rolimons value | 3,600 | rolimons.com #1 |
| backpack tf | 3,600 | backpack.tf #1 |
| trade up calculator cs2 | 2,900 | tradeupspy.com #1 |
| butterfly knife fade (a single skin) | 2,900 | pricempire.com #2 |
| strange rocket launcher tf2 (a single item) | 2,900 | backpack.tf #1 |
| cs2 market cap | 2,400 | pricempire.com #1 |

Site-level context (Semrush estimates): [V]

| Site | Monthly visits | Organic search visits | Organic share | Authority score |
|---|---|---|---|---|
| pricecharting.com | 27.3M | 6.81M | 25% | 68 |
| csfloat.com | 16.0M | 0.95M | 6% | 51 |
| rolimons.com | 13.1M | 1.04M | 8% | 54 |
| poe.ninja | 8.7M | 0.96M | 11% | 52 |
| backpack.tf | 1.7M | 0.14M | 8% | 42 |
| pricempire.com | 0.76M | 0.10M | 14% | 39 |
| tradeupspy.com | 0.40M | 0.045M | 11% | 32 |

### 6.2 What the numbers say

1. **In skins and game economies, organic search is 6% to 14% of traffic; 45% to 75% is direct.** These are habit products. Search is the acquisition channel; retention features (inventory tracking, alerts, watchlists) produce the bulk of visits. Plan the product accordingly.
2. **Brand terms dwarf generic terms.** "csfloat" (110,000) is about 17 times "trade up calculator" (6,600). Long term, brand search is the asset.
3. **Trading cards are the largest programmatic opportunity.** pricecharting.com earns 6.8M organic visits because individual card and product names carry 60,000 to 90,000 searches each. A single CS2 skin tops out near 3,000. Cards should move up the roadmap.
4. **Tools with low-authority incumbents are winnable.** tradeupspy.com ranks first or second for its category with an authority score of 32 and about 2,200 referring domains.
5. **Single-item queries are low difficulty.** A site with authority 39 ranks second for a 2,900-volume skin query. Thousands of such pages at positions 3 to 8 is the realistic year-one win.

### 6.3 Not obtained

I could not get public figures for: "cs2 skins prices", "cs2 case prices", "cs2 float checker", "steam inventory value", "osrs ge tracker", "wow token price", "poe currency prices", "tf2 key price", "fc 26 coins price", "pokemon card prices", "steam market fee calculator", "csfloat vs skinport", "best cs2 cases to invest". Pull these from Google Keyword Planner (free with an Ads account), or one month of Ahrefs or Semrush (about 130 to 140 USD), before finalising the page roadmap. Budget one day for a keyword export of roughly 20,000 terms; it is the highest-value 140 USD in the plan.

### 6.4 Query classes: high volume, low difficulty

1. `[item name] price` and bare item names, long tail. Thousands of terms at 100 to 3,000 searches.
2. `[game] [tool]`: trade-up calculator, float checker, fee calculator, inventory value, case odds and return on investment.
3. Card and sealed-product names (Pokemon first).
4. Event-driven terms: new case, new collection, new set release. Publishing a complete page within hours of a release wins before incumbents react.
5. Currency rates: WoW token, OSRS gold, PoE currency. Single-number lookup pages that update constantly.
6. Avoid as primary targets: "[marketplace] promo code", gambling and case-opening site terms, real-money trading terms that breach game terms of service.

---

## 7. Architecture, internal linking and link earning

### 7.1 Hierarchy

```
Home
  /{game}                      game hub: index value, movers, links to all categories
    /{game}/{category}         category hub (cases, knives, rifles, collections)
      /{game}/{category}/{item}  item page
  /indices                     our composite indices (the brand's core asset)
  /tools/{tool}
  /compare/{a}-vs-{b}
  /glossary/{term}
  /research/{study}            original data studies
  /statistics/{game}           quotable numbers for journalists
  /markets/{marketplace}       marketplace profiles (fees, volume, trust)
```

### 7.2 Rules

- Every indexable page is reachable in 3 clicks or fewer from the home page and has at least 5 inbound internal links. No orphans; sitemap-only pages do not get indexed on a new domain. [U]
- Breadcrumbs on every page, matching the URL and `BreadcrumbList`.
- Item page link blocks (server-rendered, 20 to 40 links in total): same collection, same weapon, same price band, most similar by price behaviour, biggest movers in category, containing case or collection, relevant tools pre-filled with the item, glossary terms used on the page.
- Hubs link to all children across paginated lists and feature "top by volume", "top movers" and "new" modules so fresh and important pages sit close to the root.
- Editorial pieces link to at least 5 item or hub pages each; item pages link back to the 1 to 3 most relevant editorial pieces.
- Descriptive anchors (item names), not "view".
- Comparison pages only for pairs with demand (marketplace vs marketplace, case vs case). Do not generate every item-pair combination.
- Glossary: 50 to 150 terms, each 150 to 400 words, linked automatically at first use on other pages.

### 7.3 Link earning for a data site

Ordered by expected return: [U]

1. **Named indices** (for example a CS2 skin market index) with a methodology page, updated daily. A citable number with a name is what journalists and Reddit quote.
2. **Statistics pages** ("CS2 skin market statistics 2027") with dated figures, charts free to reuse with attribution, and a downloadable CSV.
3. **Free tools** that need no login: trade-up calculator, fee calculator, inventory valuation, case return calculator.
4. **Embeddable widgets** (price chart, price badge, index ticker) for streamers, wikis and team sites, each with a visible attribution link back to the item page. Keep the link branded and unstyled; do not stuff keyword anchors into widgets (widget links with optimised anchors fall under Google's link spam policy [K]). The embed URLs themselves are blocked from indexing.
5. **Original studies** timed to events: case releases, major tournaments, operation announcements, market crashes. One per month.
6. **Free public API tier** with required attribution; developers building bots and overlays link to docs.
7. **Community distribution**: Reddit, Steam guides, Discord bots, a browser extension. Mostly nofollow, but it drives the brand searches and direct traffic that dominate this niche.
8. Journalist outreach with data on newsworthy moves (esports and gaming press).

Do not buy links or run guest-post campaigns; five spam updates in 2026 make it a poor bet.

---

## 8. Measurement

### 8.1 Stack (near-zero cost)

| Tool | Purpose | Notes |
|---|---|---|
| Google Search Console | Queries, indexing, CWV, rich results | Verify as a domain property on day one. UI shows 1,000 rows; API returns far more. [K] |
| GSC bulk data export to BigQuery | Full daily query and URL data without row limits | Set up immediately; it is not backfilled. Tables `searchdata_site_impression` and `searchdata_url_impression`. Cost is cents per month at this size. [K] |
| GSC generative AI performance reports | Clicks and impressions from AI features | Launched June 2026, with API access later in the year. [T] |
| GSC branded-query filter | Brand versus non-brand split | Rolled out late 2025 to 2026. [T] |
| GSC URL Inspection API | Index status of sampled URLs | Quota about 2,000 per day per property; sample each cohort daily. [K] |
| Bing Webmaster Tools | Bing index, IndexNow status, AI Performance report (Copilot citations, launched February 2026, expanded June 2026) | Import the site from GSC. [T] |
| Yandex Webmaster | Needed for Russian | Later phase. |
| Server and CDN logs | Which bots crawl what, status codes, response times | Ship logs to object storage and query with BigQuery or DuckDB. Verify Googlebot by reverse DNS or published IP ranges. |
| Privacy-friendly analytics | Sessions, retention, tool usage | Any; track returning-visitor share. |
| Rank tracking | 200 to 500 keywords | Use GSC average position for the long tail; a low-cost tracker (roughly 20 to 50 USD per month) for a fixed head-term set. [U] |
| CrUX and PageSpeed Insights API | Field Core Web Vitals per template | Free. |

### 8.2 Weekly indicators

1. Indexed pages divided by submitted pages, per sitemap and per cohort (target 70%+).
2. Count of "Crawled, currently not indexed" and "Discovered, currently not indexed", and their trend.
3. Googlebot requests per day, share that are 200, 304, 404, 5xx; average response time.
4. Share of indexable URLs crawled in the last 30 days (from logs).
5. Non-brand clicks and impressions; count of pages with at least 1 click; count of queries in positions 1 to 3, 4 to 10, 11 to 20.
6. Brand search impressions (the long-term health metric for this niche).
7. Core Web Vitals pass rate by template.
8. New referring domains.
9. AI citations and clicks (GSC and Bing reports); AI bot hits in logs.
10. Returning-visitor share and tool completions (the retention side that produces most traffic for competitors).

Annotate every Google update date against these series; review within 7 days of each update finishing.

---

## 9. Limits of this research

- The session's shared web-fetch allowance ran out part-way through. Items tagged [T] or [K] were not opened today. The most important to confirm: the exact list in Google's June 2025 structured-data retirement post, the status of Dataset in main Search, the August 2026 site reputation change, the Ahrefs AI-citation overlap figures, the Search Console generative AI report details, and the practitioner indexing post-mortems.
- Search volumes are Semrush estimates for the United States only, and cover only the terms that appeared on public overview pages. Thirteen of the requested queries have no figure (section 6.3).
- Publishing-velocity numbers, index gates and timelines are heuristics, not published thresholds.
- Country shares undercount Russia and China.

---

## Sources

Opened and read this session:

- https://developers.google.com/search/docs/fundamentals/ai-optimization-guide
- https://developers.google.com/search/docs/appearance/structured-data/product-snippet
- https://developers.google.com/search/docs/appearance/structured-data/search-gallery
- https://developers.google.com/crawling/docs/crawl-budget
- https://developers.google.com/crawling/docs/faceted-navigation
- https://indexnow.org/faq
- https://gsqi.com/marketing-blog/august-2026-google-spam-update-case-studies/
- https://hackernoon.com/google-rolls-out-its-december-2026-spam-update-the-fifth-this-year
- https://seranking.com/blog/google-core-update/
- https://www.seroundtable.com/google-drops-faq-rich-results-41298.html
- https://ahrefs.com/blog/ai-overviews-reduce-clicks-update/
- https://seerinteractive.com/insights/aio-impact-on-google-ctr-2026-update
- https://ahrefs.com/blog/llmstxt-study/
- https://rgb.ir/en/blog/core-web-vitals-thresholds-2026/
- https://www.semrush.com/website/csfloat.com/overview
- https://www.semrush.com/website/pricempire.com/overview/
- https://sv.semrush.com/website/tradeupspy.com/overview
- https://www.semrush.com/website/rolimons.com/overview/
- https://www.semrush.com/website/pricecharting.com/overview/
- https://www.semrush.com/website/poe.ninja/overview/
- https://www.semrush.com/website/backpack.tf/overview/

Found in search but not opened (title-level evidence only):

- https://developers.google.com/search/blog/2026/08/update-site-reputation-policy
- https://seroundtable.com/google-site-reputation-policy-eea-41968.html
- https://developers.google.com/search/blog/2025/06/simplifying-search-results
- https://www.seroundtable.com/google-drops-support-structured-data-types-40386.html
- https://ppc.land/google-phases-out-practice-problem-and-dataset-structured-data/
- https://seranking.com/blog/domain-age-ranking-factor/
- https://ahrefs.com/blog/how-long-does-it-take-to-rank/
- https://ahrefs.com/blog/ai-search-overlap/
- https://dev.to/apex_stack/google-only-indexed-2-of-my-100000-page-site-heres-what-im-doing-about-it-3jof
- https://dev.to/gaspricecheck/templating-got-me-to-33620-pages-indexing-them-was-the-hard-part-kem
- https://dev.to/_9848c5582063b42abecb7/i-built-8000-programmatic-seo-pages-google-indexed-zero-a-gsc-postmortem-569i
- https://developers.google.com/search/blog/2026/06/gen-ai-performance-reports
- https://developers.google.com/search/blog/2025/11/search-console-branded-filter
- https://blogs.bing.com/webmaster/February-2026/Introducing-AI-Performance-in-Bing-Webmaster-Tools-Public-Preview
- https://blogs.bing.com/search/June-2026/New-AI-Visibility-Insights-in-Bing-Webmaster-Tools-Intents-Topics-Citation-Share-Compare
- https://vercel.com/blog/the-rise-of-the-ai-crawler
- https://searchengineland.com/javascript-links-pages-invisible-ai-search-485228
- https://www.seroundtable.com/google-december-2026-core-update-42615.html
- https://web.dev/articles/defining-core-web-vitals-thresholds
