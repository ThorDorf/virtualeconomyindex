# Competitor landscape for virtualeconomyindex.com

Research date: 2026-12-16. Web research only.

## How to read this report

- **Verified** means I loaded the page in this session (the site itself, or its public Semrush traffic page). Traffic figures are Semrush estimates for the month stated; they are estimates, not measured analytics.
- **Unverified** means the statement comes from background knowledge or from a competitor's own marketing page and was not checked against the site today. Treat it as a lead to confirm, not a fact.
- **Coverage limit:** the page-fetch service was capped (100 fetches per hour, shared with other agents), so about half of my fetches were refused. Sites I could not load are marked. Semrush pages for csgoskins.gg, csgodatabase.com, steamanalyst.com and cs2cap.com returned errors on every attempt, so those four have no verified traffic number.
- Semrush "organic search traffic" appears to be counted differently from total visits (probably US-weighted). Use it to compare sites with each other, not as an exact share of visits.

## 1. Headline numbers

| Site | Vertical | Monthly visits (Semrush) | Month | Organic search traffic | Direct share | Authority score |
|---|---|---|---|---|---|---|
| coinmarketcap.com | Crypto index | 73.4M | Sep 2026 | not read | not read | 87 |
| steamdb.info | Steam data | 43.09M | Oct 2026 | 4.08M | 42.9% | 74 |
| tcgplayer.com | Trading cards | 37.1M | Oct 2026 | 11.41M | 45.5% | 80 |
| cardmarket.com | Trading cards (EU) | 36.51M | Oct 2026 | not read | not read | not read |
| fut.gg | EA FC | 35.91M | Nov 2026 | not read | not read | not read |
| futbin.com | EA FC | 33.0M (60.68M in Oct) | Nov 2026 | 3.24M | 53.2% | 72 |
| pricecharting.com | Collectibles price guide | 27.26M | Oct 2026 | 6.81M | 39.1% | 68 |
| coingecko.com | Crypto index | 23.1M | Oct 2026 | 7.07M | 50.0% | 78 |
| csfloat.com | CS2 market + float DB | 16.01M | Oct 2026 | 952K | 52.2% | 51 |
| rolimons.com | Roblox limiteds | 13.13M (8.11M in Sep) | Oct 2026 | not read | 45.6% | 54 |
| poe.ninja | Path of Exile | 8.73M (12.74M in Aug) | Oct 2026 | 956K | 50.0% | 52 |
| cs.money | CS2 market + wiki/blog | 8.71M | Oct 2026 | 1.32M | 37.6% | 55 |
| lis-skins.com | CS2 market | 8.28M | Oct/Nov 2026 | not read | not read | not read |
| warframe.market | Warframe | 7.99M | Nov 2026 | not read | not read | 51 |
| steamcharts.com | Steam player counts | 7.22M | Oct 2026 | 1.19M | 33.6% | 65 |
| skinport.com | CS2 market + blog | 2.91M | Nov 2026 | 394K | 46.5% | 49 |
| dmarket.com | Multi-game skins | 2.48M | Nov 2026 | not read | not read | not read |
| futwiz.com | EA FC | 2.06M | Nov 2026 | not read | not read | not read |
| backpack.tf | TF2 | 1.69M | Sep 2026 | 136K | 73.5% | 42 |
| scrap.tf | TF2 | 882K | Sep 2026 | not read | not read | not read |
| pricempire.com | CS2 aggregator | 759K | Nov 2026 | 104K | 47.4% | 39 |
| ge-tracker.com | OSRS | 564K ("traffic", period unlabelled) | approx. Sep 2026 | not read | not read | not read |
| sih.app | Steam inventory extension | 532K | Oct 2026 | not read | not read | not read |
| marketplace.tf | TF2 | 400K | Sep 2026 | not read | not read | not read |
| csgostash.com (old domain) | CS2 database | 50K ("traffic", period unlabelled) | approx. Sep 2026 | not read | not read | not read |

Three things stand out:

1. **Tool sites live on returning users, not search.** Direct traffic is 45 to 74% on every game-economy tool. Semrush's organic figure is a small fraction of visits for csfloat, poe.ninja, pricempire and backpack.tf, and their top keywords are almost all their own brand name ("csfloat" 110K searches, "poeninja" 60.5K, "rolimons" 90.5K, "futbin" 246K).
2. **Catalog-style price guides win non-brand search.** pricecharting.com and tcgplayer.com rank in positions 1 to 2 for product names with 60K to 90K monthly US searches ("ascended heroes etb" 90.5K, "mega charizard x ex" 74K). steamdb and steamcharts do the same for "{game} player count" and "{game} steam charts" (33K to 90K each).
3. **The largest CS2 aggregator with verified data is small.** pricempire.com has 759K visits and only 104K organic. Its non-brand wins are "cs2 market cap" (2,400 searches, position 1) and "butterfly knife fade" (2,900, position 2). The CS2 category is far from saturated in search terms.

## 2. Counter-Strike aggregators and databases

| Site | What it is | Verified URL patterns | Features | Monetization | Weaknesses to exploit |
|---|---|---|---|---|---|
| **csgoskins.gg** | Price comparison and item database; shows "37 markets" per item | `/items/{slug}`, `/items/{slug}/{exterior}` (e.g. `/items/ak-47-redline/stattrak-minimal-wear`), `/weapons/{weapon}`, `/containers/{case}`, `/collections/the-{name}-collection`, `/categories/{type}`, `/types/{knife or gloves}`, `/tournaments/{year}-{event}/sticker`, `/colors/{color}/skin`, `/films/{holo...}`, `/markets`, `/markets/{market}`, `/updates/{slug}`, `/blog` | Price range per exterior, offer counts, advanced filter search, about 40 currencies, inspect links, updates feed. API at EUR 179/month entry, 41 markets, asks only, no free tier (per cs2.sh, a competitor, unverified against csgoskins.gg) | Affiliate links to marketplaces (unverified, not disclosed on homepage); paid API | Listing prices only, no sales or buy orders; no portfolio or alerts seen on homepage; no free API; CS2 only. Traffic unverified (Semrush page failed); background estimate is low single-digit millions per month |
| **pricempire.com** | Aggregator with "40+ marketplaces", market cap and portfolio | `/cs2-items/skin/{slug}?variant={exterior}`, `/cs2-items/glove/{slug}`, `/marketcap`, `/comparison`, `/portfolio`, `/inventory`, `/indexes`, `/deals`, `/deals/{weapon}`, `/deals/50-dollar`, `/deals/cheapest-cs2-skins`, `/cs2-marketplaces`, `/cs2-skin-search/pro-player`, `/guides/{slug}`, `/pets`, `/api` | Market cap table (37,567 items), comparison, portfolio, inventory value, custom indexes, deals with deal score and liquidity score, gainers and losers, free unlimited price alerts | Free tier with 1,000 API calls. API plan USD 119.90/month (10,000 calls, overage USD 23.98 per 1,000). Enterprise USD 239.90/month (100,000 calls, history, inventory API). Marketplace affiliate links unverified | Exterior is a query parameter (`?variant=`), which is weak for indexing each variant; only 104K organic; API is expensive and metered; four games claimed but CS2-centric |
| **csfloat.com** | Marketplace first; float database (FloatDB) and inspect checker are the data part | Not loaded | Float rank database, browser extension (unverified) | Seller fees | It is a marketplace, so it will never show neutral cross-market pricing. "floatdb" has 12,100 US searches a month, which shows demand for float tools |
| **cs.money** | Marketplace with large wiki and blog | Not loaded | 3D viewer, wiki, blog (unverified) | Trading spread and fees | Organic 1.32M is the highest in the CS2 group, driven by content; content always funnels to its own shop |
| **skinport.com** | Marketplace with blog | Not loaded | Blog, public price API (unverified) | Seller fees | 394K organic; 62% of that is brand terms |
| **csgodatabase.com** | Content database | `/skins/{weapon}-{skin}/`, `/weapons/{weapon}/`, `/cases/{case}/`, `/collections/{name}/`, `/csgo-skin-price-comparison-tool/`, `/csgo-steam-status/`, `/terminology/`, `/rarity/` | Price comparison tool, Steam status page, weekly care package page | Display ads (unverified); affiliate disclosure verified ("may earn a commission") | Thin data, still "csgo" in URLs, no history charts seen |
| **steamanalyst.com** | Long-running price analyst | Not loaded | "Fair price" with manipulation flag; covers Dota 2; API from USD 100/month, bids at USD 300 (per cs2.sh, unverified) | API, premium (unverified) | Dated; traffic unverified |
| **csgostash / stash.clash.gg** | Classic skin database, now under a gambling brand's subdomain | Not loaded | Item, case and collection galleries (unverified) | Promotes the parent case-opening site (unverified) | Old domain shows only 50K traffic; the move to a gambling subdomain is a trust and ad-policy problem we can avoid |
| **tradeit.gg blog** | Trading bot site with heavy SEO blog | Not loaded | "Best X skins", "cheapest Y" listicles (unverified) | Trade fees | Content is sales-led |
| **Portfolio tools (Casemove, Steamfolio, SIH extension)** | Inventory and storage-unit managers | Not loaded | sih.app 532K visits verified via Semrush | Freemium (unverified) | Fragmented; none ties portfolio value to a public index |
| **Case investing (csstonks and similar)** | Case price and supply trackers | Not loaded | Unverified | Unverified | Small hobby projects; a real "case index" page set is open |
| **New API entrants: cs2cap.com, cs2.sh, CSMarketAPI, Skinstrack, CSPriceAPI** | Data API vendors | cs2cap has Market Cap, Indexes, Deals, Compare, Market Rates, Inventory Value, Trade-Up Finder pages | cs2cap: 39 markets, 12 with buy orders, free tier, Starter USD 19/month, Business EUR 279/month. cs2.sh: 6 markets, USD 75 and USD 200/month. CSMarketAPI from USD 9.99. Skinstrack from USD 24.99 | Subscriptions | Prices span USD 10 to 300 a month, which is the reference range for our paid data tier |

## 3. Other game-economy data sites

| Site | What it is | URL patterns and features | Monetization | Weaknesses |
|---|---|---|---|---|
| **poe.ninja** | Path of Exile 1 and 2 economy and build statistics | Verified: `/poe1/economy/{league}/{category}`, `/poe2/economy/{league}/{category}`, `/poe1/builds`, `/poe1/data` (data dumps), `/stats`, `/docs` | "Support the site" page; ads (unverified) | No per-item SEO landing pages in the sitemap sense; traffic swings with league launches (12.74M in Aug to 8.73M in Oct) |
| **ge-tracker.com** | OSRS flipping tool, "758.9k+ users" | Verified: `/item/{slug}` (e.g. `/item/twisted-bow`), `/osrs-item-list` (4,733 items), `/osrs-market-watch` (nine market indexes), `/ge-tax-calculator`, `/guides/view/{slug}`, `/landing/{topic}`, `/blog/{slug}`. Email and SMS alerts, 5-minute graphs, profit tracking with RuneLite import | Premium with 2-day trial, sponsorship page. Prices not shown on homepage | Most tools sit behind login, so little is indexable |
| **prices.runescape.wiki** | Official-wiki real-time prices fed by RuneLite | Not loaded. Free, open API (unverified) | None | Proof that a free open API coexists with a paid tool (ge-tracker) |
| **warframe.market** | Player-to-player trade listings | Not loaded. 7.99M visits verified. Related: overframe.gg 6.47M | Ads, supporter tier (unverified) | Listings, not analytics; no price history depth (unverified) |
| **backpack.tf / marketplace.tf / scrap.tf** | TF2 price list, classifieds, store | Not loaded (homepage returned binary). 1.69M, 400K, 882K visits. "strange rocket launcher tf2" (2,900) ranks 1 | Premium, ads (unverified) | 73.5% direct, a shrinking community, dated UI |
| **rolimons.com** | Roblox limiteds values | Verified: `/item/{assetId}`, `/catalog`, `/tradecalculator`, `/trades`, `/deals`, `/players`, `/games`, `/groups`, `/roblox-catalog/{category}`, `/article/{slug}`, `/marketplace/new`. Value list, trade ads, calculator, leaderboards, game analytics, Discord bots | Ads with consent manager (network unverified) | Numeric IDs in URLs; ranks for broad terms like "roblox faces" (18,100), showing catalog pages can rank beyond trading |
| **futbin.com / fut.gg / futwiz.com** | EA FC player card prices | futbin not loaded; keyword "toni kroos fc" (22,200) position 1 shows per-player pages rank | Ads, premium (unverified) | Extreme seasonality: 60.68M in Oct to 33.0M in Nov |
| **steamdb.info / steamcharts.com** | Steam-wide data | Per-app pages; "{game} player count" and "{game} steam charts" queries | steamdb has no ads (unverified) | Neither covers item prices or the Steam Community Market per game in depth |
| **WoW (wowtoken, Undermine Exchange), EVE (EVE Tycoon, Adam4EVE, evemarketer), Rust and Dota 2 item sites** | Single-game trackers | Not loaded | Unverified | Unverified. All are single-game silos, and none converts in-game values to real money |

## 4. Collectibles and index models

| Site | Structure worth copying | Monetization |
|---|---|---|
| **pricecharting.com** (verified) | `/category/{name}`, `/brand/{type}/{brand}`, `/console/{platform}` with region prefixes. Categories: video games, trading cards, comics, Funko, LEGO, coins. Tools: collection tracker, Lot Value Calculator, Big Movers, Item Demand Reports, Trends compare, photo appraiser, API, iOS and Android apps, 8 languages, currency selector | Ads with paid ad-free option, PriceCharting Pro subscription (price not shown on homepage), eBay and Amazon affiliate commissions (stated in footer), own marketplace |
| **tcgplayer.com** | Marketplace whose price guide pages rank for card and set names ("tcgplayer pokemon card values" 22,200) | Marketplace fees |
| **cardmarket.com** | EU equivalent, 36.51M visits | Marketplace fees |
| **coingecko.com** (verified menus) | Listing by market cap, Categories, Chains, New, Gainers and Losers, Compare, Converter, Global Chart, Exchanges (four types), Learn, Research, Reports, Glossary, Newsletter, Portfolio, App, Widgets, API. 34 languages. Has already extended the same template to stocks, commodities and ETFs | Premium, API plans, advertising, enterprise |
| **coinmarketcap.com** | Same model, 73.4M visits | Ads, API (unverified) |
| **NFT floor price sites** | Per-collection floor pages; CoinGecko has absorbed this as a menu item | Unverified |

## 5. The 10 most transferable page-type patterns

1. **Per-item page with one URL per variant.** csgoskins.gg `/items/ak-47-redline/factory-new`; ge-tracker `/item/twisted-bow`. Use path segments, not query parameters, for exterior and StatTrak.
2. **Parent group hubs.** `/weapons/ak-47`, `/containers/kilowatt-case`, `/collections/...`, pricecharting `/console/{platform}`. These catch "{weapon} skins" and "{case} contents" queries.
3. **Facet pages.** csgoskins.gg `/colors/{color}/skin`, `/tournaments/{event}/sticker`; pricempire `/deals/50-dollar`. Target "cheapest", "under $X", "red skins", "best {weapon} skins".
4. **Market-cap and index tables.** pricempire `/marketcap` ranks 1 for "cs2 market cap"; ge-tracker has nine OSRS indexes; CoinGecko's home table. This is the page type our name promises.
5. **Marketplace profile pages.** csgoskins.gg `/markets/{market}`, pricempire `/cs2-marketplaces`, CoinGecko exchanges. They rank for "{marketplace} review / fees / promo code" and carry affiliate links.
6. **Gainers, losers, trending, new.** CoinGecko, pricempire, pricecharting Big Movers. Fresh daily pages that earn return visits and social shares.
7. **Calculators and converters.** `/ge-tax-calculator`, rolimons `/tradecalculator`, CoinGecko Converter, pricecharting Lot Value Calculator, cs2cap Trade-Up Calculator. For us: trade-up, case ROI, fee calculator, and game-currency-to-USD converters.
8. **Update and release pages.** csgoskins.gg `/updates/{slug}`. New case or sticker drops create search spikes within hours; pricecharting wins "{new set} card list" the same way (60,500 searches).
9. **Inventory and portfolio value.** pricempire `/inventory`, rolimons player pages, pricecharting collection tracker. Drives sign-ups and direct return traffic.
10. **Per-game stat pages.** steamdb and steamcharts "{game} player count". For us: per-game economy overview pages (market size, volume, top items).

Supporting pattern: evergreen guides and glossary (`/guides/{slug}`, `/terminology/`, CoinGecko Learn and Glossary), plus localization (CoinGecko 34 languages, pricecharting 8). CS2 audiences are heavily non-US (csfloat: Germany 9.2%, Poland 7.8%, Turkey 4.8%).

## 6. Gaps a new site could rank for in 6 to 12 months

- **CS2 long-tail variant pages.** Incumbents either skip per-variant URLs (pricempire) or lack sales data and history (csgoskins.gg). Pages with real sold prices, buy orders, spread and history per variant are a clear quality edge.
- **CS2 case and capsule investing.** Case supply, drop status, ROI and price index pages. Only small hobby sites serve this (unverified).
- **Neutral marketplace comparisons.** "{market A} vs {market B}", fee tables, cash-out cost. The top organic players (cs.money, skinport, tradeit) are sellers and cannot be neutral.
- **Steam Community Market beyond CS2.** Rust, Dota 2, TF2 and smaller Steam games have dated or thin trackers; backpack.tf is at 1.69M and 73.5% direct.
- **Game currency in real money.** WoW Token, OSRS gold and bonds, EVE PLEX, PoE divine orbs, Roblox Robux, EA FC coins. Each has a single-game tracker at best, and no site shows them side by side in USD.
- **New-release pages.** Fast pages for each new case, collection, league or set. Speed beats authority here.
- **Non-English pages** for German, Polish, Turkish, Portuguese and Russian CS2 searchers.

Harder targets: EA FC (two sites above 30M), Pokemon and other TCG (tcgplayer, pricecharting, cardmarket), Roblox (rolimons), PoE (poe.ninja). Enter these with cross-game index pages rather than item-by-item competition.

## 7. The cross-vertical angle nobody owns

**A CoinGecko-style index of virtual economies with real-money values across games.** Every incumbent I checked is a single-game silo or, in pricecharting's case, physical collectibles only. Nobody publishes:

- One table ranking virtual economies and their top assets by market cap and volume across CS2, Rust, Dota 2, TF2, OSRS, WoW, EVE, PoE, Roblox and EA FC.
- A game-currency "FX board" in USD and EUR with history.
- Named, citable indexes (for example a "VEI CS2 100", a case index, a cross-game composite) that journalists and creators can quote. pricempire's `/indexes` and ge-tracker's market indexes prove the idea inside one game.
- Cross-market spread data (lowest ask versus highest buy order per item across marketplaces) as a public, neutral dataset. This also fits the existing CS arbitrage work.

CoinGecko extending its template to stocks and commodities shows the "index of everything" structure generalizes. The name virtualeconomyindex.com matches this position exactly.

## 8. Traffic benchmarks for new entrants

Hard data on year-1 and year-2 traffic is scarce and I found no published figures. What exists:

| Entrant | Evidence | Reading |
|---|---|---|
| pricempire.com | 759K visits, 104K organic, authority 39, 7.3K referring domains (Nov 2026, verified). Launch around 2021 is unverified | A focused CS2 aggregator reaches under 1M visits after several years |
| fut.gg | 22.76M (Sep 2026) and 35.91M (Nov 2026), now above futbin's 33.0M. Launch around 2022 is unverified | A better product can overtake a 10-year incumbent in a few years, but this is an outlier in a huge vertical |
| poe2scout.com | Similarweb global rank about 312,719 (Oct 2026); visit count not clearly labelled | A fast follower on a new game launch gets tens of thousands of visits, not millions |
| cs2cap.com | No traffic data retrievable | Unknown |

Planning ranges (my estimate, not sourced data): year 1, 30K to 150K monthly visits if 20,000+ quality item pages are indexed and at least one tool earns links; year 2, 300K to 1M if two or three verticals and localization are live. Reaching pricempire's level by end of year 2 is a credible stretch goal. Above that requires a product people open daily (portfolio, alerts, extension), because every incumbent gets about half its traffic direct.

## 9. Implications for the product plan

- Build search entry pages (items, variants, hubs, facets, releases) and a retention product (inventory value, alerts, indexes) together. Search alone caps out at pricempire scale.
- Price the data tier between the low-cost API entrants (USD 10 to 25) and the incumbents (USD 120 to 300). A free tier with attribution earns backlinks.
- Publish neutral data. Marketplace-owned content dominates CS2 organic results and cannot be neutral.
- Avoid gambling and case-opening ad partners so mainstream ad networks stay available.
- To confirm before build: verified traffic for csgoskins.gg, csgodatabase.com and steamanalyst.com; ad networks used by each site; premium prices for ge-tracker, pricecharting Pro, CoinGecko and backpack.tf; all rows marked "not loaded".

## Sources

Traffic (Semrush public pages):
- https://www.semrush.com/website/pricempire.com/overview/
- https://www.semrush.com/website/csfloat.com/overview
- https://www.semrush.com/website/cs.money/overview/
- https://www.semrush.com/website/skinport.com/overview/
- https://www.semrush.com/website/csgostash.com/overview/
- https://www.semrush.com/website/poe.ninja/overview/
- https://www.semrush.com/website/rolimons.com/overview/
- https://www.semrush.com/website/futbin.com/overview/
- https://www.semrush.com/website/fut.gg/overview/
- https://www.semrush.com/website/backpack.tf/overview/
- https://www.semrush.com/website/ge-tracker.com/overview/
- https://pl.semrush.com/website/warframe.market/competitors
- https://www.semrush.com/website/steamdb.info/overview/
- https://www.semrush.com/website/steamcharts.com/overview/
- https://www.semrush.com/website/pricecharting.com/overview/
- https://www.semrush.com/website/tcgplayer.com/overview/
- https://www.semrush.com/website/coingecko.com/overview/
- https://www.semrush.com/website/coinmarketcap.com/competitors/
- https://www.similarweb.com/website/poe2scout.com/competitors

Sites loaded directly:
- https://csgoskins.gg/
- https://pricempire.com/
- https://pricempire.com/subscribe
- https://www.csgodatabase.com/
- https://www.ge-tracker.com/
- https://poe.ninja/
- https://www.rolimons.com/
- https://www.pricecharting.com/
- https://www.coingecko.com/

Competitor-written comparisons (treat as biased):
- https://cs2.sh/resources/best-cs2-skin-price-apis
- https://cs2cap.com/cs2cap-vs-csgoskins-gg

Attempted but not retrieved (errors or fetch cap): Semrush pages for csgoskins.gg, csgodatabase.com, steamanalyst.com and cs2cap.com; https://csgoskins.gg/markets/csfloat; https://warframe.market/; https://backpack.tf/ (binary response); https://ahrefs.com/websites/pricempire.com/competitors (redirect not followed).
