# 03 - Data sources and legal feasibility (virtualeconomyindex.com)

Date: 2026-12-16. Operator assumption: single developer established in Denmark (EU). This is research, not legal advice; the items flagged in section B.10 should be confirmed with a Danish lawyer or the relevant authority before monetisation starts.

## 0. How to read this report

**Verification status.** The shared web-fetch budget for the session ran out after about a dozen page loads, so only part of this report was checked against live official pages. Every row and claim carries one of two marks:

- **[V]** = read on the official page during this session (2026-12-15/16).
- **[U]** = unverified: from prior knowledge (cutoff mid-2026) or from search-result titles only. Treat as a lead; a worker must open the official docs/terms before building on it.

Pages actually read: Steam Web API Terms of Use, Steam Subscriber Agreement, Steam branding guidelines, Skinport `/v1/items` docs, CSGOSKINS.GG API docs, both RuneScape wiki real-time price pages, two news reports on Spillemyndigheden enforcement. Everything else is [U].

**Headline conclusions**

1. Almost no source says "commercial display allowed" in writing. The realistic top tier is "official documented API, free, no known prohibition on ad-supported display". Paid data subscriptions are a much stricter use than advertising: several game publishers' API terms are understood to forbid paywalling their data [U]. Design the paid product around our own derived data (indexes, history, alerts, exports of our aggregates), not resale of raw third-party feeds.
2. Steam itself is the weakest legal footing: the Subscriber Agreement licence is personal and non-commercial, bars commercial exploitation and bars "Automation" [V]. The Community Market JSON endpoints are undocumented. Every skin price site uses them anyway; it is tolerated grey area, not permission.
3. Price history cannot be bought back cheaply later. Start snapshotting every permitted source on day one; our own archive becomes the asset and the basis of our own database right.
4. Do not carry ads or affiliate links for skin betting or case-opening sites. Promoting unlicensed gambling is a criminal offence in Denmark, and an individual was fined DKK 100,000 for it in 2023 [V].

---

## Part A - Data sources

### A.1 Counter-Strike 2: Valve / Steam

| Source | Official? | Endpoint examples | Auth | Rate limits | Bulk | History | Cost | Terms on commercial use / display |
|---|---|---|---|---|---|---|---|---|
| Steam Web API (`api.steampowered.com`) | Yes, documented | `ISteamEconomy/GetAssetPrices/v1?appid=730`, `ISteamEconomy/GetAssetClassInfo/v1`, `IEconItems_{appid}/GetSchema*`, `GetPlayerItems` [U: CS2 schema/inventory methods are largely non-functional for app 730; `GetAssetPrices` returns in-game store prices, not market prices] | Free API key tied to a Steam account | 100,000 calls/day [V] | No market price bulk | None | Free | Licence is to show Steam Data "to end users for their personal use via your Application"; "personal to you and specific to your Application"; must not imply endorsement; must post a privacy policy; Valve may terminate at any time without notice; terms dated July 2010 and silent on "commercial" [V] |
| Community Market `priceoverview` | Undocumented | `steamcommunity.com/market/priceoverview/?appid=730&currency=3&market_hash_name=...` | None | Not published. Community-observed roughly 20 requests/minute per IP, with multi-minute 429 blocks [U] | No, one item per call | No (lowest, median, 24h volume only) | Free | Governed by the Subscriber Agreement: personal non-commercial licence (2.A), no commercial exploitation (2.G), no "scripts, bots, macros, or other non-human-controlled systems" (4.C) [V] |
| Community Market `search/render` | Undocumented | `steamcommunity.com/market/search/render/?appid=730&norender=1&start=0&count=100` | None | Same throttling; page size capped at 100, sometimes reduced [U] | Paged; a full CS2 crawl is roughly 250+ pages [U] | No | Free | Same as above |
| `itemordershistogram` | Undocumented | `steamcommunity.com/market/itemordershistogram?item_nameid=...&currency=3&language=english` | None, but `item_nameid` must be scraped from each listing page [U] | Stricter than priceoverview [U] | No | No (order book depth only) | Free | Same |
| `pricehistory` | Undocumented | `steamcommunity.com/market/pricehistory/?appid=730&market_hash_name=...` | Requires logged-in session cookie [U] | Per account [U] | No | Yes, full lifetime daily/hourly medians [U] | Free | Same, plus it puts a personal Steam account at risk of restriction |
| Inventory | Undocumented | `steamcommunity.com/inventory/{steamid}/730/2?l=english&count=2000` | None for public inventories | Very strict per IP [U] | n/a | n/a | Free | Same; also personal data (GDPR) |

Assessment: use the Web API key for what it legitimately covers (login via Steam OpenID, asset class info). Treat market endpoints as grey: low request rate, single well-identified IP, no logged-in scraping, no `pricehistory`. Prefer to obtain Steam prices through a paid aggregator that carries that risk under contract.

### A.2 Counter-Strike 2: third-party marketplaces

| Source | Official API? | Endpoint examples | Auth | Rate limits | Bulk | History | Terms / notes |
|---|---|---|---|---|---|---|---|
| **Skinport** | Yes, public docs | `GET api.skinport.com/v1/items?app_id=730&currency=EUR` [V]; `GET /v1/sales/history` (aggregated 24h/7d/30d/90d stats) [U for response shape] | None for these endpoints [V] | 8 requests per 5 minutes, shared between both endpoints; responses cached 5 minutes; `Accept-Encoding: br` mandatory or HTTP 406 [V] | Yes, all items in one call; 16 currencies incl. DKK [V] | Aggregates only, no time series | No licence or attribution terms on the docs page [V]; site ToS not checked [U] |
| **CSFloat** | Yes (`docs.csfloat.com`) [U] | `GET csfloat.com/api/v1/listings?market_hash_name=...` [U] | API key from profile, `Authorization` header [U] | Enforced, exposed via response headers, not published [U] | No documented all-items price endpoint [U] | Per-item sales history endpoint exists but is undocumented [U] | Terms not checked [U]. Ask for permission; they run a partner ecosystem |
| **DMarket** | Yes (`docs.dmarket.com/v1/swagger.html` seen in search) | `/exchange/v1/market/items?gameId=a8db&currency=USD`, aggregated-prices and last-sales endpoints [U] | Key pair, each request signed (Ed25519) [U] | Documented per endpoint group [U] | Aggregated prices by title list (batched) [U] | Last sales per item [U] | Built for trading bots; display terms not checked [U]. Also covers Dota 2, Rust, TF2 |
| **Waxpeer** | Yes | `api.waxpeer.com/v1/prices?game=csgo` [U] | Key optional for prices [U] | [U] | Yes [U] | No | Terms not checked [U] |
| **BitSkins** | Yes (v2) | `api.bitskins.com/market/insell/730` [U] | None for public market summary; key for the rest [U] | [U] | Yes (min/avg/max, quantity) [U] | Per-item sales via key [U] | Terms not checked [U] |
| **Market.CSGO** | Yes | `market.csgo.com/api/v2/prices/USD.json`, `prices/class_instance/USD.json` [U] | None for price dumps; key for the rest [U] | About 5 req/s with key [U] | Yes [U] | Per-item history via key [U] | Russian-market oriented; check sanctions and payment exposure before any affiliate deal [U] |
| **SkinBaron** | Yes, account-holder API | `api.skinbaron.de/GetExtendedPriceList` (POST) [U] | API key [U] | [U] | Yes [U] | Limited [U] | German operator; ask in writing [U] |
| **ShadowPay** | Yes (v2) | `api.shadowpay.com/api/v2/user/items/prices` [U] | Bearer token [U] | [U] | Yes [U] | No | [U] |
| **White.market** | Partner API plus public price export files [U] | JSON export per app [U] | None for exports [U] | n/a | Yes [U] | No | [U] |
| **Tradeit, Skinbid, GamerPay, SkinsMonkey** | No public price API known [U] | Internal JSON only | - | - | - | - | Scraping would breach site terms. GamerPay is a Danish company: easiest partnership conversation [U] |
| **Buff163, YouPin898** | No official API | Internal endpoints behind login cookie | Account session | Aggressive bans | - | - | **High risk**: ToS violation, account bans, Chinese operators, login-walled data (stronger database-right and contract exposure). Only via a licensed aggregator |

Pattern: marketplaces want comparison-site traffic. For each one, the path is (1) join the affiliate programme, (2) get a one-line written confirmation that listing their prices with a link is welcome. That converts most "terms not checked" rows into a written licence at zero cost.

### A.3 Item metadata and images

| Source | Status | Notes |
|---|---|---|
| ByMykel/CSGO-API (GitHub) | Community project. JSON files (`skins.json`, `crates.json`, `stickers.json`, `collections.json`, etc.) in many languages, served from GitHub [U]. Licence believed MIT for the code [U] | Underlying names, descriptions and images remain Valve IP. Vendor a pinned copy rather than calling it at runtime |
| Game files (`items_game.txt`, `csgo_english.txt`) | First-hand; mirrored by SteamDatabase's GameTracking repositories [U] | Best long-term source: build our own parser so new cases appear within hours of a patch |
| Steam CDN economy images | `community.<cdn>.steamstatic.com/economy/image/{icon_url}/360fx360f` [U] | No published licence for third-party sites. Universally hotlinked and tolerated. Grey: keep the "not affiliated" notice, comply promptly with any Valve request |

### A.4 Paid aggregators (shortcuts)

| Vendor | What it sells | Display / resale position | Cost |
|---|---|---|---|
| **CSGOSKINS.GG API** | `/api/v1/prices`, `price-histories` (daily, up to 365d), `offer-links`, item details; Bearer key; per-minute limits per endpoint (Pro: prices 10/min) [V] | **You may not display individual market prices in public applications; only an aggregate price you compute** [V]. Unsuitable for per-market comparison tables, usable for an index | Pro and Business plans; prices not captured [U] |
| **Pricempire API** | 50+ markets incl. Buff and YouPin, history [U] | A dedicated API terms page exists (`pricempire.com/api-terms`) but could not be loaded [U]. They are a direct competitor; expect restrictions on competing public display | Paid tiers [U] |
| **Steamwebapi.com** | Steam market, inventories, third-party market prices incl. Buff; CS2, Rust, Dota 2 [U from search titles] | Markets itself to marketplaces and trading platforms [U]; redistribution terms not read | Tiered [U] |
| **SteamApis.com** | Steam market item dumps (`/market/items/730`), inventories [U] | [U] | Pay per request [U] |
| **CSPriceAPI, cs2.sh, SteamAnalyst API** | Newer multi-market price APIs (seen in search) [U] | [U] | [U] |

Rule for any paid vendor: get an explicit written clause covering (a) public display per market, (b) caching and permanent storage of history, (c) use in derived indexes that we sell. Without (b) and (c) the purchase does not build an asset. Note the vendor usually obtains Buff/Steam data by scraping; a contract shifts but does not eliminate upstream risk.

### A.5 Other games

| Game / source | Official? | Endpoints | Auth and limits | Bulk / history | Terms and risk |
|---|---|---|---|---|---|
| **Old School RuneScape** - wiki real-time prices | Community (wiki + RuneLite), Jagex-tolerated | `prices.runescape.wiki/api/v2/osrs/latest`, `/mapping`, `/5m`, `/1h`, `/timeseries?id=&lookback=` (6h, 24h, 7d, 30d, 6m, 1y) [V] | No key. Descriptive User-Agent with contact required; default agents (python-requests, curl, Java, etc.) are blocked. No explicit rate limit; do not loop per item id [V] | All items in one call; history up to 1 year [V] | Wiki content is CC BY-NC-SA 3.0; the page does not address commercial use of API data. Operators ask real-time pipeline users to contact them on Discord [V]. Ask before running ads against it |
| **RuneScape 3** | Same wiki API at `/api/v2/rs` [V]; official Jagex `secure.runescape.com/m=itemdb_rs/api/catalogue/detail.json?item=` and `/api/graph/{id}.json` [U] | No key; Jagex endpoints throttle hard [U] | Wiki: bulk. Jagex: per item, 180 days [U] | Same as OSRS |
| **Path of Exile 1/2** | Official developer API (OAuth, app registration by request); poe.ninja is unofficial | Public stash and currency-exchange scopes [U]; `poe.ninja/api/data/...` [U] | Approval needed; dynamic rate-limit headers [U] | poe.ninja: bulk per league | GGG states the trade-search API is not for third-party sites [U]. poe.ninja has no licence: ask the owner. Grey |
| **Warframe** - warframe.market | Semi-official public API (v2) [U] | `api.warframe.market/v2/...` | No key; about 3 req/s [U] | Per item orders and statistics | Terms [U] |
| **EVE Online** - ESI | Yes | `esi.evetech.net/markets/{region_id}/orders/`, `/markets/{region_id}/history/?type_id=`, `/markets/prices/` [U] | No auth for public market data; error limits, plus a dedicated market-orders rate limit rolled out 24 Feb 2026 (CCP dev blog title, seen in search) | Bulk by region; about 1 year daily history [U] | CCP Developer License Agreement: believed to allow ad-funded apps but restrict charging real money for access [U]. Read before the paid tier |
| **World of Warcraft** - Blizzard Game Data API | Yes | `/data/wow/token/index`, `/data/wow/auctions/commodities`, `/data/wow/connected-realm/{id}/auctions` [U] | OAuth client credentials; 36,000 requests/hour [U] | Hourly snapshots, no history (must archive) | Blizzard Developer API Terms: ad-supported sites exist at scale; selling access to the data is believed restricted [U] |
| **Guild Wars 2** | Yes | `api.guildwars2.com/v2/commerce/prices?ids=`, `/commerce/listings` [U] | No key; about 600 req/min [U] | 200 ids per call; no history | ArenaNet content terms [U] |
| **Albion Online** - Albion Online Data Project | Community, crowd-sourced | `europe.albion-online-data.com/api/v2/stats/prices/{item}`, `/stats/history/` (site seen in search) | No key; about 180/min [U] | Multi-item calls; history | Open project; data quality depends on uploaders [U] |
| **Final Fantasy XIV** - Universalis | Community, crowd-sourced | `universalis.app/api/v2/{world}/{itemIds}`, `/history/` [U] | No key; about 25 req/s [U] | 100 ids per call; history | Open; Square Enix materials licence limits commercial use of game art [U] |
| **Team Fortress 2** | backpack.tf (key, restricted access) and prices.tf [U] | `IGetPrices/v4` [U] | Key | Bulk | backpack.tf terms restrictive toward competing sites [U]. Grey |
| **Dota 2, Rust** | Steam Market only (same grey status); DMarket covers both; SCMM publishes a Rust API (seen in search) [U] | - | - | - | As Steam |
| **Roblox limiteds** - Rolimons | Unofficial | `api.rolimons.com/items/v2/itemdetails` [U] | No key; about 1 call/min requested [U] | All items in one call | No licence; ask. Audience is largely minors: stricter ad and consent rules. Grey |
| **Hypixel SkyBlock** | Yes | `api.hypixel.net/v2/skyblock/bazaar`, `/skyblock/auctions` [U] | Bazaar needs no key [U] | Bulk | Hypixel API policy: believed to forbid paywalling API-derived features [U] |
| **Torn** | Yes | `api.torn.com/v2/market/...` [U] | Per-user key, about 100 req/min [U] | Per item | Key-sharing disclosure rules [U] |
| **Elder Scrolls Online** - TTC | No API; downloadable add-on price table [U] | - | - | Bulk file | No licence. Grey |
| **EA FC (FUT)** | No official API; Futbin/Futwiz forbid scraping [U] | - | - | - | High risk |
| **Lost Ark, New World, Diablo 4** | No usable official western market API [U] | - | - | - | Skip |

### A.6 Trading cards and collectibles

| Source | Status | Terms and notes |
|---|---|---|
| **Scryfall** bulk data (Magic) | Free, official, daily bulk files via `api.scryfall.com/bulk-data`; includes USD, EUR and MTGO prices [U] | Guidelines believed to forbid paywalling Scryfall data and simple repackaging; prices to be treated as stale after 24h [U]. Good for ad-supported pages, not for paid tier |
| **Pokemon TCG API** (pokemontcg.io) | Free with key, includes TCGplayer and Cardmarket prices [U] | Reported to be migrating to a paid successor (Scrydex) [U]; confirm before relying on it |
| **TCGplayer API** | Closed to new developers for several years [U] | Not available; affiliate programme still open |
| **Cardmarket** | API closed to new applicants; daily public price-guide and product-catalogue JSON downloads exist [U] | Terms for the downloads not checked [U]. EU operator, strong database-right position: get permission |
| **PriceCharting API** | Paid subscription with token [U] | Public display terms [U] |
| **eBay Browse API** | Free with developer account, about 5,000 calls/day; active listings only; sold-item data needs the restricted Marketplace Insights API [U] | eBay API licence restricts building price or market analytics from its data [U]. Use for affiliate "buy now" modules, not indexes |

### A.7 Crypto-adjacent (optional) and FX

| Source | Status | Notes |
|---|---|---|
| CoinGecko API | Free Demo tier (about 30 calls/min, monthly cap) with mandatory attribution; paid tiers for commercial scale [U] | Read API terms before displaying next to ads [U] |
| NFT floor prices | OpenSea API (key), CoinGecko NFT endpoints, Alchemy; Reservoir is believed to have wound down its NFT API in 2025 [U] | Low priority; crypto content also raises MiCA and financial-promotion questions |
| **ECB euro reference rates** | Official, free: `ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml` (also 90-day and full-history files), published about 16:00 CET on TARGET days [U] | Free reuse with source attribution; rates are "for information only" [U]. Includes DKK, USD, CNY, GBP; no RUB since 2022 [U] |
| Frankfurter | Open-source API over ECB data, no key [U] | Self-host or just parse the ECB XML |
| Danmarks Nationalbank | Official DKK rates [U] | Optional |

### A.8 Ranking

**Tier 1 - official or openly documented, free, no known bar on ad-supported display**
Skinport API [V], ECB rates, EVE ESI, Guild Wars 2 API, Blizzard Game Data API, Hypixel bazaar, Universalis, Albion Online Data Project, warframe.market, Scryfall bulk. (All but Skinport are [U] on terms; most are believed to restrict paywalling.)

**Tier 2 - allowed with a key, attribution, user-agent or a quick permission request**
OSRS/RS3 wiki prices (user-agent, CC BY-NC-SA context: ask) [V], CSFloat, DMarket, Waxpeer, BitSkins, SkinBaron, ShadowPay, White.market, Market.CSGO, Steam Web API (within its terms) [V], CoinGecko Demo, Torn, Pokemon TCG API, paid aggregators under a written display clause.

**Tier 3 - grey area**
Steam Community Market JSON endpoints, Steam CDN images, ByMykel metadata (Valve IP underneath), poe.ninja, Rolimons, TTC, backpack.tf, Cardmarket downloads, eBay Browse for analytics, CSGOSKINS.GG for anything beyond aggregates.

**Tier 4 - prohibited or high risk**
Buff163 and YouPin scraping, logged-in Steam `pricehistory` scraping, Futbin/Futwiz, TCGplayer scraping, scraping Tradeit/Skinbid/GamerPay/SkinsMonkey, PoE trade-search API, reselling any third-party raw feed.

### A.9 Recommended launch set

Page counts are order-of-magnitude estimates [U].

| Phase | Sources | Pages unlocked | Effort | Risk |
|---|---|---|---|---|
| Launch | Metadata from game files + pinned ByMykel copy; **Skinport** (bulk, 5-minute polling stays inside 8 calls/5 min); public bulk price lists from **Waxpeer, BitSkins, Market.CSGO, White.market**; keyed **DMarket** and **CSFloat**; **ECB** FX | About 25,000-35,000 CS2 item pages (every skin x wear x StatTrak, stickers, cases, agents, charms), plus cases, collections, weapon and marketplace hub pages | Low: 5-7 simple pollers | Low once affiliate/permission emails are sent |
| Launch, flagged | **Steam Market** price via slow `search/render` crawl (one pass every few hours) or via one paid aggregator | Steam price column, which users expect | Low | Grey; isolate behind a feature flag so it can be switched off in minutes |
| Month 2-3 | **OSRS + RS3 wiki** (after Discord contact), **EVE ESI**, **GW2**, **Universalis**, **WoW token + commodities** | About 4,000 OSRS, 15,000+ EVE types x regions, 25,000+ GW2 items, 15,000+ FFXIV items x worlds | Medium | Low |
| Month 4+ | Albion, Warframe, Hypixel, Scryfall (about 100,000 card printings), Rust and Dota 2 via DMarket/Skinport | Large long tail | Medium | Low to medium |
| Only with contracts | Buff163/YouPin via licensed aggregator; Cardmarket; PriceCharting | High-demand columns | Money | Medium |

Engineering rules that follow from the terms: one config entry per source holding its rate limit, cache TTL, required headers, attribution string and a kill switch; a descriptive User-Agent with a contact address on every request; store raw snapshots forever; record for each source the date and URL of the terms relied on.

---

## Part B - Legal and compliance (Denmark / EU)

### B.1 Valve trademarks and brand rules

- Steam branding guidelines [V]: only approved logo artwork; the logo must stand alone; it must not suggest that non-Valve material is "sponsored, endorsed, licensed by, or affiliated with Valve"; Steam marks must not be "the primary or prominent feature" of non-Valve material; attribution text naming Valve Corporation is required when the logo is used; Valve may demand changes or removal.
- Practical rules: use "Steam", "Counter-Strike", "CS2" as plain descriptive words (referential use is permitted under EU trade mark law when in accordance with honest practices). No Valve logos in our logo, favicon, social avatars or ad creatives. The domain contains no Valve mark, which is good; keep sub-brands that way (avoid names like "steam-prices").
- Footer on every page: "virtualeconomyindex.com is not affiliated with, endorsed or sponsored by Valve Corporation. Steam, Counter-Strike and related logos are trademarks or registered trademarks of Valve Corporation. All other trademarks belong to their owners. Prices are informational and may be delayed." Add equivalent lines per game publisher (Jagex, CCP, Blizzard, ArenaNet, Square Enix all publish their own fan-content wording [U]).
- Item images are Valve copyright (or licensed to Valve by workshop artists). Use is tolerated industry-wide, not licensed. Never put item art on merchandise or in paid ads.

### B.2 Steam Subscriber Agreement and Web API terms

- SSA (last updated 10 September 2026) [V]: 2.A licence is for "personal, non-commercial use"; 2.G forbids exploiting the Content and Services "for any commercial purpose"; 4.C forbids "scripts, bots, macros, or other non-human-controlled systems"; 3.D lets Valve change or close any Subscription Marketplace.
- Web API terms [V]: 100,000 calls/day; licence is personal to the key holder and application; no implied endorsement; privacy policy required; tell users what Steam Data is stored; termination at will.
- Consequences: (1) never crawl with the operator's personal Steam account logged in, because the realistic sanction is account or market restriction; (2) keep the Web API key for user-initiated features (login, "value my inventory"); (3) treat the market crawler as replaceable; (4) there is a contract-law argument that the SSA does not bind an anonymous non-logged-in visitor, but do not build the business on it.

### B.3 EU database right

- Directive 96/9/EC gives the maker of a database a 15-year sui generis right against extraction or re-utilisation of all or a substantial part where there was substantial investment in obtaining, verifying or presenting the contents; implemented in Denmark by the catalogue rule in section 71 of the Copyright Act [U]. Repeated systematic extraction of insubstantial parts is also caught.
- Case law to know [U]: *British Horseracing Board v William Hill* (C-203/02: investment in creating data does not count); *Innoweb v Wegener* (C-202/12: a dedicated meta-search engine re-utilised a substantial part); *Ryanair v PR Aviation* (C-30/14: where no database right exists, website terms can still restrict scraping by contract); *CV-Online Latvia v Melons* (C-762/19: infringement requires harm to the maker's ability to recoup its investment).
- Application: single prices are facts with no copyright. Risk arises from systematically copying a marketplace's whole listing database against its terms. Using an official API within its terms is a licence. Linking back with affiliate links reduces the "harm to investment" argument, since we send buyers. US-only makers (Valve) generally cannot claim the EU sui generis right, but contract and copyright still apply [U]. EU operators (Skinport, SkinBaron, Cardmarket, GamerPay) can claim it, so written permission matters most there.
- Upside: our archive of normalised history and computed indexes is itself protected. Put a clear data licence and anti-scraping clause in our own terms.

### B.4 GDPR, cookies and Google's consent rules

- Storing or reading anything on a device that is not strictly necessary (advertising, analytics cookies) needs prior opt-in consent under the Danish Cookie Order (ePrivacy implementation); the Agency for Digital Government supervises cookies and Datatilsynet supervises GDPR [U]. Refusing must be as easy as accepting; no pre-ticked boxes; consent must be logged and withdrawable.
- Google requires publishers serving ads through AdSense, Ad Manager or AdMob to users in the EEA and UK (since January 2024) and Switzerland (since July 2024) to use a **Google-certified CMP integrated with the IAB TCF**; without it only limited ads serve [U; Google help article 13554116 seen in search]. **Consent Mode v2** signals (`ad_storage`, `ad_user_data`, `ad_personalization`, `analytics_storage`) must be passed for EEA traffic [U]. Check the currently required TCF version when choosing a CMP [U].
- Minimum set: certified CMP (Google's own Privacy and Messaging tool is free; Cookiebot/Usercentrics, CookieYes and others are certified [U]); default-denied Consent Mode; cookieless analytics for pre-consent measurement; privacy policy listing vendors, purposes, retention and transfers; records of processing; processor agreements with host, analytics and email providers.
- Steam login: SteamID, persona name, avatar and inventory contents are personal data. Collect the minimum, state the purpose, offer deletion, and do not publish per-user portfolio pages without an explicit opt-in. A large share of the audience is under 18: do not enable personalised advertising for users known to be minors.

### B.5 Danish Marketing Practices Act

- The Act requires that the commercial intent of any commercial practice, including advertising, be clearly disclosed (hidden advertising ban, section 6(4) [U on numbering]); the E-Commerce Act also requires commercial communications to be identifiable [U]. The Consumer Ombudsman enforces this actively and has reported influencers to the police (search results from Forbrugerombudsmanden and Dansk Erhverv seen).
- Rules: label every affiliate link or block at the point of display, before the click ("Ad" / "Affiliate link - we may earn a commission"; "Reklame" or "Annonce" on any Danish-language page). A footer disclosure alone is not enough. Sponsored articles carry the label at the top.
- Rankings: under the Omnibus changes to EU consumer law, a site that ranks offers must disclose the main ranking parameters and mark paid placement [U]. Default sort must be genuinely by price, or the paid influence must be stated. Publish a "How we make money" page.
- Fees and total price: show whether a marketplace price includes buyer fees where known, to avoid misleading price comparisons. Extra restraint applies to marketing directed at under-18s [U].

### B.6 Gambling: skin betting and case-opening sites

- Offering games of chance or betting to Danes requires a Danish licence under the Gambling Act; skins count as stakes and prizes with economic value. Spillemyndigheden has treated skin betting as illegal unlicensed gambling since at least 2018-2019: in 2019 it obtained a Copenhagen City Court order for ISPs to block 25 sites, 15 of them skin betting sites, noting that they often target under-18s [V, europeangaming.eu]. Blocking rounds have continued annually [U].
- **Advertising for unlicensed gambling is itself a criminal offence** under the Gambling Act's advertising ban (section 59; exact subsection to be confirmed [U]). In November 2023 an individual was fined DKK 100,000 (two fines of DKK 50,000, one per website) for advertising unlicensed games on two websites, after Spillemyndigheden reported him to the police [V, iGamingBusiness]. Danish streamers have also been fined [U, search titles].
- Case-opening sites (paid randomised cases with withdrawable or resellable skins) fit the same analysis: stake, chance, prize of economic value. None is known to hold a Danish licence [U]. Assume their ads and affiliate links are illegal for a Danish operator regardless of site language, because the advertiser is established in Denmark and the site is available to Danes.
- A political agreement of 24 October 2025 ("Spilpakke 1") and a follow-up bill tighten gambling marketing and child protection further; Spillemyndigheden ran a campaign on gambling elements in children's games in October 2026 [V for existence, casinobeats.com; details U].
- Decisions: no ads, sponsorships or affiliate links for skin betting, case opening, case battles, jackpot or coinflip sites. Block the gambling and "gambling-like" categories in AdSense and any ad network. Exclude such sites from marketplace comparison tables. Editorial coverage of Valve's own in-game cases (drop odds, expected value) is information, not promotion of unlicensed gambling, but keep it factual. Ask Spillemyndigheden in writing if in doubt; they answer such enquiries.
- This removes the highest-paying affiliate category in the niche, which is also a positioning advantage: a clean site is acceptable to mainstream ad networks and to Google.

### B.7 Digital Services Act (if accounts or comments are added)

- User comments, public watchlists or profiles make the site a hosting service and an online platform. Micro and small enterprises (under 50 staff and EUR 10 million turnover) are exempt from most platform-specific duties (transparency reports, internal complaint system, trusted flaggers, etc.) [U].
- Duties that still apply [U]: a single electronic point of contact for authorities and for users; terms that explain moderation rules and tools; a notice-and-action mechanism for reporting illegal content; a statement of reasons to affected users when content is removed or accounts restricted; reporting suspected serious crimes; providing user numbers to the authority on request. The Danish Digital Services Coordinator is the Competition and Consumer Authority [U].
- Simplest route: launch without user-generated content; add comments later with a report button, a moderation policy page and an email template for statements of reasons.

### B.8 VAT on subscriptions and merchant of record

- B2C digital services are taxed in the consumer's member state. Below EUR 10,000 per year of cross-border EU B2C digital sales, a Danish seller may charge Danish VAT (25%) on all of them; above it, destination-country VAT applies and is reported through the One Stop Shop return via the Danish Tax Agency [U]. Danish VAT registration is mandatory above DKK 50,000 annual turnover [U]. Two pieces of location evidence per customer must be kept. Non-EU consumers bring further registrations (UK, Norway, Switzerland, US states).
- A merchant of record (Paddle, Lemon Squeezy, or Stripe's managed-payments offering [U]) is the legal seller to the consumer: it charges and remits VAT and sales tax worldwide, issues invoices, and handles chargebacks and refunds. We then make a single B2B supply to the MoR. Typical cost about 5% + USD 0.50 per transaction [U]. For a solo developer this is clearly worth it.
- Still ours to do: Danish bookkeeping and VAT registration; reverse-charge reporting for B2B services sold to Google Ireland (ads) and foreign affiliate networks; consumer-law basics, including the 14-day withdrawal right for digital subscriptions and the express-consent waiver for immediate access [U].

### B.9 "Investment" style content

- Skins and in-game items are not financial instruments under MiFID II and not crypto-assets under MiCA unless tokenised, so investment-advice licensing and the investment-recommendation rules do not apply to commentary on them [U]. No Danish FSA licence is needed for price data, indexes or opinion on skins.
- General law still applies: no misleading claims about returns (Marketing Practices Act); no "guaranteed", "risk-free" or "safe investment" wording; disclose when the author holds the items discussed; never accept payment to talk up specific items.
- Standard disclaimer for index, "top movers" and forecast pages: "Informational only, not financial, investment or tax advice. Virtual items are not regulated financial instruments; they can lose all value and the publisher of the game can change or remove them at any time. Past prices do not indicate future prices."
- Use "index", "price tracker" and "market data" rather than "invest", "portfolio returns" or "ROI" in titles aimed at minors. Do not call the indexes "benchmarks" for financial products. If crypto or NFTs are added, re-check MiCA marketing rules and Danish FSA guidance on finfluencers first [U].
- Danish tax note (content opportunity): the Danish Tax Agency publishes guidance that gains on skins can be taxable (page "Skins og skat" seen in search).

### B.10 Items to confirm with a professional or authority before monetising

1. Exact wording and subsection of the Gambling Act advertising ban, and a written view from Spillemyndigheden on case-opening affiliate links.
2. Whether any paid tier touches data from EVE, Blizzard, Hypixel, Scryfall, GW2 or the RuneScape wiki in a way their terms forbid.
3. Written display permission from each EU-based marketplace.
4. Current Google CMP/TCF version requirement at the time of the AdSense application.
5. VAT set-up (registration timing, MoR contract treatment) with an accountant.

---

## Sources

Read during this session:

- https://steamcommunity.com/dev/apiterms
- https://store.steampowered.com/agreement
- https://partner.steamgames.com/doc/marketing/branding
- https://docs.skinport.com/items
- https://csgoskins.gg/docs
- https://oldschool.runescape.wiki/w/RuneScape:Real-time_Prices
- https://runescape.wiki/w/RuneScape:Real-time_Prices
- https://europeangaming.eu/portal/latest-news/2019/04/10/43123/danish-authorities-to-cease-illegal-skin-gambling-sites/
- https://igamingbusiness.com/legal-compliance/legal/denmark-issues-fines-for-illegal-games-advertising/
- https://casinobeats.com/2026/10/27/denmark-gambling-elements-childrens-gaming-campaign/

Found in search but not read (open these first when verifying [U] items):

- https://pricempire.com/api-terms and https://pricempire.com/api
- https://steamwebapi.com/pricing and https://www.steamwebapi.com/api/doc
- https://docs.dmarket.com/v1/swagger.html
- https://cspriceapi.com/docs/data-coverage
- https://www.steamanalyst.com/developers/docs
- https://www.github.com/ByMykel/CSGO-API
- https://rust.scmm.app/docs
- https://www.albion-online-data.com/api-site/api.html
- https://developers.eveonline.com/blog/market-orders-rate-limit-rolls-out-on-february-24-2026
- https://wiki.guildwars2.com/wiki/API:Best_practices
- https://runescape.wiki/w/RuneScape:Grand_Exchange_Market_Watch/Usage_and_APIs
- https://support.google.com/adsense/answer/13554116
- https://support.google.com/adsense/answer/13554020
- https://www.google.com/about/company/user-consent-policy-help.html
- https://tax.dk/jv/ja/J_A_23_1.htm (Danish legal guide, gambling)
- https://tax.dk/jv-2021-1/ja/J_A_19_4_1.htm (advertising ban, internet and payment blocking)
- https://svmn.dk/media/okknobsa/spilpakke-1-et-mere-ansvarligt-spilmarked.pdf
- https://www.retsinformation.dk/eli/ft/202512L00127/pdf
- https://www.dr.dk/nyheder/indland/eksperter-youtube-stjerner-reklamerer-ulovligt-pengespil
- https://kfst.dk/media/46021/gode-rad-til-bloggere-om-skjult-reklame.pdf
- https://forbrugerombudsmanden.dk/media/50805/budskaber-fra-informationsmoede.pdf
- https://www.lovguiden.dk/praksisoversigt/skjult-reklame-influencer
- https://skat.dk/skole/gaming-og-betting/skins-og-skat
