# 08 - Data sources and compliance

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

Date: 2026-12-16. Status: planning document. It agrees with `docs/01-decisions.md`; where the two differ, the decisions file wins and this document is corrected.

**Revision note (2026-12-16).** This document was revised after the evidence review (`docs/research/08-evidence-search.md`, `docs/research/09-evidence-demand-and-traffic-model.md`, `docs/research/10-evidence-product-and-revenue.md`; decisions EVD-1 to EVD-7). The assumption register and the validation experiments are in `docs/14-assumptions-evidence-and-validation.md`. Any figure marked "estimate" is a planning assumption, not a measurement. The main change here is in section 4: two expansion sources (Scryfall and the Old School RuneScape wiki) are now needed for the second-vertical pilot in phase 1 (POS-6), so what must be verified and asked about them comes first.

**Revision note (minimal first, 2026-12-16).** Decisions MIN-1 to MIN-6 apply: each source now carries its phase (section 2), permission emails go out in week 1 without holding up launch (DATA-6), and services that are not used at launch (Cloudflare, R2, Sentry, Grafana Cloud, staging) are removed from the processor list and the checklist.

This is not legal advice. It records what one developer in Denmark can reasonably do, what remains uncertain, and what to ask a lawyer or an authority (section 11.2).

**Readers.** Coding models implement one connector per task from section 2 without making design decisions. The owner uses sections 5 to 12 to send permission emails, publish the legal pages and accept the remaining risks knowingly.

## 0. Verification status used in this document

| Mark | Meaning |
|---|---|
| **Verified 2026-12-16** | Read today on the page at the URL given. The fetch tool sometimes served a stored copy; where it reported the copy date, the date is given. |
| **Research-verified** | Read on the official page by the research thread on 2026-12-15 or 2026-12-16 (`docs/research/03-data-and-legal.md`). Not re-read today. |
| **Verify** | Not confirmed on a primary source. This comes from earlier knowledge or from search-result titles. The task that first depends on it must open the official page, confirm or correct the fact, and update this document in the same pull request. |

Verification today stopped early. The web-fetch budget shared by all agents ran out after about fourteen page loads, and the sandbox blocks direct requests to the marketplace hosts, so no live response could be recorded. The official pages of BitSkins (site error) and Market.CSGO (page needs JavaScript) could not be read. Every connector task therefore starts with the step "open the documentation, record one real response, compare it with this document".

## 1. Source policy

### 1.1 The binding rules

| Decision | Rule as applied here |
|---|---|
| DATA-3 | Every stored observation carries the source identifier and the observation time in Coordinated Universal Time. Every displayed number shows its marketplace and its age. A connector that cannot supply both is not built. |
| DATA-4 | Only official or documented public endpoints, within their published limits, with a descriptive User-Agent header. No scraping of sites that have no API. No logged-in Steam endpoints. No Buff163 or YouPin scraping. Every connector has a kill switch in configuration. Steam Community Market prices are low-rate, public-endpoint only, and the first thing switched off on a complaint. |
| DATA-5 | The paid tier sells only our own derived data: indexes, history of our aggregates, spreads, liquidity scores, alerts and exports of those. No export or API response may be a copy of one third party's raw feed. |
| DATA-6 | In the first week the owner emails each marketplace for permission to display prices and for affiliate terms (templates in section 7). Launch does not wait for replies; a complaint or a refusal switches that connector off the same day (DATA-4). |
| DATA-7 | Exchange rates come from the European Central Bank daily reference rates, needed only once the currency selector ships; until then prices are stored and shown in United States dollars. |
| DATA-1 | Ingestion archives from the first day, before pages exist. Archiving does not wait for permission replies; public display follows the class rules below. |
| MIN-4 | Launch sources need no account and no key. Phase 0: the ByMykel catalogue, Skinport, White.market and the Steam Community Market at a low request rate. Phase 1: Waxpeer, BitSkins and Market.CSGO, each only if its price list is confirmed keyless. Phase 2: CSFloat and DMarket, which need keys, one at a time once the owner has created the key. No connector is built before its phase (MIN-1). |

### 1.2 Rules every connector obeys

1. **User-Agent.** Every request sends `User-Agent: VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/methodology/data-sources/; data@virtualeconomyindex.com)`. The value lives in `Ingestion:UserAgent`. The owner creates the mailbox `data@virtualeconomyindex.com` at simply.com (HOST-3) before ingestion starts, or points the address at an existing mailbox.
2. **One server address.** All requests leave from the production server. No proxies, no address rotation, no retries designed to get around a block.
3. **Rate limits.** Each source has a `System.Threading.RateLimiting` limiter built from configuration (TECH-4, TECH-13). Our interval is always slower than the documented limit. On HTTP 429 or 403 the connector stops for the time in `Retry-After`, or for 15 minutes when the header is absent, and doubles the pause on each repeat up to 6 hours.
4. **Configuration.** Each source has one section, `Connectors:<ConnectorName>` (key names are fixed in `docs/06-architecture.md` section 8), with at least: `Enabled` (kill switch for requests), `DisplayEnabled` (kill switch for showing the source's data on pages, in the public API and in exports), `BaseAddress`, `PollingIntervalSeconds`, `RateLimit:TokenLimit`, `RateLimit:TokensPerPeriod`, `RateLimit:PeriodSeconds`, `AttributionText`, `TermsUrl`, `TermsReviewedOnDate`. Switching one off is a one-line change: a merged configuration change, or a changed setting that the publish workflow writes into `web.config` followed by a re-run of that workflow; either is live within minutes (MIN-3, HOST-5; `docs/06-architecture.md` section 5.2). There is no server shell or container to restart.
5. **No personal data from sources.** Connectors store prices and quantities only. Seller names, Steam identifiers, avatars and trade links that appear in a response are discarded before storage and removed from fixtures.
6. **Fixtures.** The first step of every connector task is to record one real response and commit it under `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/<ConnectorName>/Fixtures/`, named `<endpoint>-<yyyy-MM-dd>.json`. Bulk responses are cut to the first 200 items plus any edge cases found (null price, zero quantity, unusual characters in a name). API keys, cookies and personal data are removed. Parser tests run against the fixture, never against the network.
7. **Terms record.** The pull request states the URL of the terms and documentation relied on and the date they were read. The same values go into `TermsUrl` and `TermsReviewedOnDate`.

### 1.3 The four risk classes

| Class | Definition | Rule |
|---|---|---|
| 1. Permitted | Official, documented, free endpoint with no known bar on advertising-supported display. | Use within limits. Attribute and link to the source. Display from launch. |
| 2. Conditional | Documented endpoint that needs a key, a signed request, attribution or a quick permission request, or whose display terms have not been read. | Archive from the day its connector runs. The owner sends the permission email (section 7.1) in the first week, or when the connector's phase starts (DATA-6). Display does not wait for a reply: it is allowed once the terms page has been read and contains no prohibition. A refusal or complaint sets `DisplayEnabled` to false the same day. |
| 3. Grey | Undocumented or tolerated endpoint, or content owned by a publisher with no licence for third-party sites. | Lowest practical request rate. Behind its own kill switch. Never the only source for a page. Never in a paid product in raw form. Switched off first on any complaint, with no argument. |
| 4. Prohibited | Needs a login we are not entitled to automate, has no API, or its terms forbid our use. | Never built. Listed in section 3 so that nobody proposes it again without a contract. |

## 2. Launch source register for Counter-Strike 2

**Phases (MIN-4).** Each subsection below states its phase. A source is built in its phase, not before (MIN-1).

| Source | Section | Phase | Why |
|---|---|---|---|
| ByMykel CSGO-API catalogue | 2.1 | 0 | No key; the catalogue every page needs |
| Skinport | 2.3 | 0 | No key |
| White.market | 2.9 | 0 | No key |
| Steam Community Market | 2.10 | 0, at a low request rate | No key; grey area, first switched off on a complaint (DATA-4) |
| Waxpeer | 2.6 | 1, if its price list is confirmed keyless | Key believed optional |
| BitSkins | 2.7 | 1, if confirmed keyless | Key believed not needed for the price list |
| Market.CSGO | 2.8 | 1, if confirmed keyless | Key believed not needed for the price files |
| CSFloat | 2.4 | 2 | Needs a key the owner creates |
| DMarket | 2.5 | 2 | Needs a key pair the owner creates |
| European Central Bank exchange rates | 2.11 | when the currency selector ships (DATA-7) | Not needed while everything is in dollars |

A phase 1 source whose price list turns out to need a key moves to phase 2.

### 2.0 The normalised observation

Every price connector emits records of this shape. Storage types and table names are defined by the data platform documents; this section fixes meaning only.

| Field | Meaning |
|---|---|
| Source identifier | Fixed per connector, for example `skinport`. |
| Market hash name | The Steam `market_hash_name` string exactly as received, for example `AK-47 | Redline (Field-Tested)`. This is the join key to the catalogue. Names that match no catalogue item go to an "unmatched" log and are not stored as prices. |
| Variant qualifier | Optional. Used when one market hash name covers several priced variants (Doppler phases). Null otherwise. |
| Lowest ask | Lowest current listing price, as a decimal in major units of the source currency (dollars, not cents). Null when nothing is listed. |
| Highest bid | Highest current buy order. Null when the source has no bids or does not publish them. |
| Quantity | Number of units listed. Null when unknown; zero only when the source says zero. |
| Currency | ISO 4217 code of the two prices. |
| Observed time | The time we received the response, in Coordinated Universal Time. A source-supplied update time is stored separately as "source time" when present. |
| Price basis | `BuyerPays` when the lowest ask is what a buyer pays before payment-method charges, `BeforeBuyerFee` when the marketplace adds a buyer fee on top. Comes from configuration per source. |

Conversion to United States dollars (URL-3) happens after storage, using the exchange-rate table of section 2.11. Connectors never convert.

### 2.1 Catalogue and metadata: ByMykel CSGO-API data set

| Aspect | Detail |
|---|---|
| Phase | 0 (MIN-4). |
| Provides | The item catalogue: names, market hash names, rarity, collections, containers and their contents, wear ranges, image references. No prices. |
| Endpoints | `https://raw.githubusercontent.com/ByMykel/CSGO-API/main/public/api/en/<file>`. Files: `all.json`, `skins.json`, `skins_not_grouped.json`, `stickers.json`, `sticker_slabs.json`, `keychains.json`, `collections.json`, `crates.json`, `keys.json`, `collectibles.json`, `agents.json`, `patches.json`, `graffiti.json`, `music_kits.json`, `base_weapons.json`, `highlights.json`, `pets.json`, `inventory.json`. |
| Authentication and headers | None. Send our User-Agent. |
| Limits and our interval | No published limit; it is a file on GitHub. We fetch the files once every 6 hours and compare a content hash. We do not call it per page view. A copy of the last good import is kept in `Storage:CatalogueDataDirectory` (`App_Data/catalogue-data` in the simply.com web space, kept across publishes) so the site never depends on GitHub being reachable. |
| Field mapping | `skins_not_grouped.json` has one record per variant with `market_hash_name` (this becomes our variant key; it can be null on some collectibles, and those records are catalogue-only). `skins.json` has one record per skin (this becomes the canonical item of URL-2). `crates.json` and `collections.json` give membership for case and collection pages. Exact field names: confirm against the fixture. |
| Pitfalls | The hosted set ships only `en` and `zh-CN`; other languages must be generated with the repository's scripts. Field names have changed between versions, so pin a commit hash in `Connectors:ByMykelCatalogue:PinnedCommit` for tests and follow `main` only in the scheduled import, which must fail safely (keep the previous catalogue) when the shape changes. Never delete an item because it vanished from a file (URL-5). |
| Terms | The repository carries an MIT licence label. That licence covers the maintainer's code and compilation. Names, descriptions and images remain the property of Valve. Keep the licence notice on the data sources page and credit the project. |
| Risk class | 3 (grey), because of the Valve content underneath. Low practical risk. |
| Kill switch | `Connectors:ByMykelCatalogue:Enabled`. Switching it off freezes the catalogue; it does not remove pages. |
| Fixture | Commit a 200-record cut of `skins_not_grouped.json`, `skins.json`, `crates.json` and `collections.json`. |
| Verification | File list, URL pattern, languages and the MIT label: Verified 2026-12-16 at https://www.github.com/ByMykel/CSGO-API (stored copy dated 2026-10-27). The licence text itself was not read: Verify at the repository's `LICENSE` file. |

Longer-term source (not a launch task): our own parser of the game files `items_game.txt` and `csgo_english.txt`, so new containers appear within hours of a game update. Verify where those files can be obtained lawfully before planning it.

### 2.2 Item images

**Decision: hot-link from the Steam content delivery network at launch. Do not copy item images to our own storage.**

| Aspect | Detail |
|---|---|
| URL pattern | `https://community.cloudflare.steamstatic.com/economy/image/{icon_url}/{width}fx{height}f`, where `icon_url` comes from the catalogue. The host name and the size suffix live in `Images:SteamBaseUrl` and `Images:Sizes`. Verify the current host name and suffix against one catalogue record. |
| Why hot-link | (1) Item art is Valve's copyright and no licence exists for third-party sites. A copy on our server is a reproduction we made; a link to Valve's own file is the weaker claim and is what the whole industry does. (2) Removal on request is one configuration change. (3) No storage, bandwidth or image pipeline for one developer. (4) The network already serves resized images. |
| Costs accepted | Valve can change URLs or block our referrer; the visitor's browser contacts a Valve host, which the privacy policy must disclose (section 8.5); we cannot convert formats. |
| Required safeguards | All image URLs are built by one service, `IItemImageUrlProvider`, with a mode setting `Images:Mode` = `SteamHotLink`, `SelfHosted` or `Placeholder`. Every `<img>` has explicit width and height, lazy loading below the fold, and a local placeholder SVG shown on error. Pages must remain complete with `Placeholder` mode. |
| Never | Item art in paid advertising, on merchandise, in our logo or favicon, or inside files we sell. Automatically generated social images use charts and text only until Valve or a lawyer says otherwise. |
| Risk class | 3 (grey). Kill switch: `Images:Mode` set to `Placeholder`. |
| Verification | URL pattern: Verify. Absence of a licence: research-level only. |

### 2.3 Skinport

| Aspect | Detail |
|---|---|
| Phase | 0 (MIN-4). |
| Provides | Lowest ask, quantity, and minimum, maximum, mean and median listing price for every item in one call. Aggregated sales statistics through a second endpoint. No bids. No time series. |
| Endpoints | `GET https://api.skinport.com/v1/items?app_id=730&currency=USD&tradable=false`. Second endpoint `GET https://api.skinport.com/v1/sales/history?app_id=730&currency=USD` (path and shape: Verify). |
| Authentication | None. |
| Required headers | `Accept-Encoding: br` is mandatory; without it the API answers HTTP 406. In .NET set `AutomaticDecompression = DecompressionMethods.Brotli` on the handler. Plus our User-Agent. |
| Documented limit | 8 requests per 5 minutes, shared between both endpoints. Responses are cached by Skinport for 5 minutes. |
| Our interval | `/v1/items` once every 5 minutes; `/v1/sales/history` once every 60 minutes. That is at most 2 requests in any 5-minute window. |
| Response shape | A JSON array. Per element: `market_hash_name` → market hash name; `version` → variant qualifier (Doppler phase or null; the documentation says the unique key is name plus version); `min_price` → lowest ask (null when `quantity` is 0); `quantity` → quantity; `currency` → currency; `updated_at` → source time (Unix time; confirm seconds in the fixture); `item_page` → outbound link target; `suggested_price`, `max_price`, `mean_price`, `median_price` are stored as extra attributes only. Highest bid is null. |
| Currency and units | Decimal major units in the requested currency. Request `USD` so no conversion is needed. Price basis `BuyerPays` (Verify that Skinport adds no buyer fee). |
| Terms on display | The documentation page states no licence, attribution or display terms. The site terms of use were not read: Verify. Skinport GmbH is a European Union company and can claim the database right, so written permission matters most here. |
| Risk class | 2, moving to 1 on written permission. |
| Kill switch | `Connectors:Skinport:Enabled`. |
| Fixture | 200-item cut of `/v1/items` including one item with `quantity` 0 and one with a non-null `version`. |
| Verification | `/v1/items` endpoint, parameters, header, limit, fields: Verified 2026-12-16 at https://docs.skinport.com/items (stored copy of the same day). Sales history page failed to load today: Verify at the Skinport documentation. |

### 2.4 CSFloat

| Aspect | Detail |
|---|---|
| Phase | 2 (MIN-4): needs a key, created by the owner when this connector task starts. |
| Provides | Individual active listings with price and float value. No documented bulk price list, no documented bids, no documented history. |
| Endpoint | "Get all listings": `GET https://csfloat.com/api/v1/listings` (the documentation page was read today but the tool stripped the URL, so the exact path is Verify). Query parameters confirmed today: `page` (default 0), `limit` (default 50, maximum 50), `sort_by` (default `best_deal`; includes `lowest_price`), `category` (0 any, 1 normal, 2 StatTrak, 3 Souvenir), `market_hash_name`, `type` (`buy_now` or `auction`), `min_price` and `max_price` in cents, and others. |
| Authentication | API key created on the CSFloat profile under the "developer" tab, sent as `Authorization: <key>` with no prefix. The documentation says endpoints that need a key state so; the listings endpoint does not state it. Always send the key anyway (Verify whether anonymous calls still work). The key is the secret `Connectors__CsFloat__ApiKey`. The owner creates the account and key. |
| Documented limit | None published; the API answers HTTP 429 when exceeded. Rate-limit response headers are believed to exist: Verify their names in the fixture and honour them. |
| Our interval | One request per item: `?market_hash_name=<name>&sort_by=lowest_price&type=buy_now&limit=1`. Default limiter: 1 request every 3 seconds (configuration). Tier A (the 2,000 items with the highest turnover in our own data) once every 2 hours; all other items once every 48 hours as budget allows. Because background work runs in steps of at most 45 seconds every 5 minutes (TECH-4), this limiter allows only about 4,300 requests a day, so in practice tier A is refreshed about every 11 hours and the other items rarely; the crawl resumes from its cursor across calls. The permission email asks CSFloat for a bulk price endpoint; if granted, this crawl is replaced. |
| Response shape | Listing fields: `id`, `created_at`, `type`, `price`, `state`, `seller`, `item`. Item fields include `market_hash_name`, `float_value`, `is_stattrak`, `is_souvenir`. Mapping: `item.market_hash_name` → market hash name; `price` of the first result → lowest ask; highest bid null; quantity null (the endpoint gives no total; Verify whether a count header or field exists). Discard `seller` entirely: it is personal data. |
| Currency and units | `price` is an integer in United States cents (the documentation states cents for `min_price` and `max_price`, and the example price `260000` matches; confirm in the fixture). Divide by 100. Price basis `BuyerPays` (Verify). |
| Terms on display | None on the documentation page. Site terms not read: Verify. |
| Risk class | 2. |
| Kill switch | `Connectors:CsFloat:Enabled`. |
| Fixture | One listings response with the `seller` object removed. |
| Verification | Authentication header, parameters, maximum page size, field names, cents: Verified 2026-12-16 at https://docs.csfloat.com/ (stored copy, date not reported). Base URL, rate-limit headers, terms: Verify. |

### 2.5 DMarket

| Aspect | Detail |
|---|---|
| Phase | 2 (MIN-4): needs a key pair, created by the owner when this connector task starts. |
| Provides | Best ask and best bid ("target") with counts per title, and last sales per title for up to 12 months. Also covers Dota 2, Rust and Team Fortress 2, which makes this connector reusable if those games are added (the expansion order is decided at gate B, POS-6). |
| Endpoints | Base `https://api.dmarket.com`. Best prices: DMarket's blog announces `/marketplace-api/v1/market-depth` as the replacement for `/price-aggregator/v1/aggregated-prices`, working "in the same way"; method, parameters and response fields were not shown: Verify in the Swagger file. Last sales: `GET /trade-aggregator/v1/last-sales?gameId=a8db&title=<market hash name>&limit=20` (limit 1 to 20). Game identifier `a8db` for Counter-Strike 2: Verify. |
| Authentication | Key pair created in DMarket account settings. Every request carries `X-Api-Key` (public key, lowercase hexadecimal), `X-Sign-Date` (Unix seconds, not older than 2 minutes) and `X-Request-Sign` (`dmar ed25519 ` followed by the hexadecimal Ed25519 signature of method + path with query + body + timestamp). Secrets: `Connectors__DMarket__ApiKey` (public key), `Connectors__DMarket__ApiSecret`. The server clock must be synchronised. Use a key with no trading or withdrawal permission if DMarket offers scoped keys (Verify); the account holds no balance and no items. |
| Documented limit | The documentation says only that rate limiting is used and points to a help article; no numbers were found. Verify. |
| Our interval | Default limiter: 1 request per second. Best prices for all titles in batches (batch size per the Swagger file), one full pass every 30 minutes. Last sales are not polled at launch. |
| Response shape | Expected per title: title, best offer price and offer count, best order price and order count. Mapping: title → market hash name; best offer price → lowest ask; best order price → highest bid; offer count → quantity. Field names: take them from the fixture. |
| Currency and units | DMarket returns prices as strings, in cents on some endpoints and in dollars on others. Decide per endpoint from the fixture by comparing one item with the public site, and write a unit test that pins it. Currency is `USD`. Price basis: Verify whether the buyer pays a fee on top. |
| Terms on display | The API is built for trading bots; display terms not read: Verify. DMarket runs a public affiliate programme, which suggests comparison traffic is welcome. |
| Risk class | 2. |
| Kill switch | `Connectors:DMarket:Enabled`. |
| Fixture | One market-depth response and one last-sales response. A signing test uses a fixed key and timestamp and compares against a known signature. |
| Verification | Base URL, three headers, Ed25519 scheme, 2-minute rule: Verified 2026-12-16 at https://docs.dmarket.com/v1/swagger.html. Last-sales endpoint: read today on a third-party mirror of the OpenAPI file, https://apis.io/apis/dmarket/dmarket-aggregator-api/ (stored copy dated 2026-12-12), so confirm on the official file. Endpoint replacement: Verified 2026-12-16 at https://dmarket.com/blog/new-endpoint-on-dmarket (post date not captured). |

### 2.6 Waxpeer

| Aspect | Detail |
|---|---|
| Phase | 1 (MIN-4), only if the price list is confirmed to work without a key; otherwise 2. |
| Provides | A bulk price list: lowest ask and listed count per item. Bids and history: not used. |
| Endpoint | `GET https://api.waxpeer.com/v1/prices`, believed to take `?game=csgo` (parameter: Verify). |
| Authentication | Believed optional for this endpoint: Verify. If a key is needed the secret is `Connectors__Waxpeer__ApiKey`. |
| Documented limit | Not found. Our interval: once every 10 minutes. |
| Response shape | Believed: `{ "success": true, "count": n, "items": [ { "name", "min", "max", "avg", "count", "steam_price" } ] }`. Mapping: `name` → market hash name; `min` → lowest ask; `count` → quantity; highest bid null. Verify every name in the fixture. |
| Currency and units | **Conflict to resolve.** Earlier knowledge says Waxpeer prices are integers in thousandths of a dollar (1000 = 1 dollar). The documentation front page read today shows an example `min_price: 12.40` labelled "USD instant buy". The connector task must settle the unit from the fixture by checking one well-known item against the public site, and pin it in a unit test. Do not store `steam_price`: it is Waxpeer's copy of Steam data. |
| Terms on display | No API-specific terms on the documentation page; general terms of use not read: Verify. |
| Risk class | 2. |
| Kill switch | `Connectors:Waxpeer:Enabled`. |
| Verification | Endpoint existence: Verified 2026-12-16 at https://docs.waxpeer.com/. Everything else: Verify. |

### 2.7 BitSkins

| Aspect | Detail |
|---|---|
| Phase | 1 (MIN-4), only if the price list is confirmed to work without a key; otherwise 2. |
| Provides | A bulk summary of items on sale: minimum, average and maximum price and quantity per item. |
| Endpoint | Believed `GET https://api.bitskins.com/market/insell/730`. |
| Authentication | Believed none for this endpoint; other endpoints use an `x-apikey` header. Secret name if needed: `Connectors__BitSkins__ApiKey`. |
| Documented limit | Not found. Our interval: once every 10 minutes. |
| Response shape | Believed `{ "list": [ { "skin_id", "name", "price_min", "price_max", "price_avg", "quantity" } ] }`. Mapping: `name` → market hash name; `price_min` → lowest ask; `quantity` → quantity; highest bid null. |
| Currency and units | Believed integers in thousandths of a dollar (1000 = 1 dollar). An unofficial wrapper's notes read today say all platform transactions are in United States dollars. Settle from the fixture. |
| Terms on display | Not read. |
| Risk class | 2. |
| Kill switch | `Connectors:BitSkins:Enabled`. |
| Verification | All Verify. The official documentation at `bitskins.com/docs/api` returned an error today. If the endpoint turns out to need a logged-in session or is undocumented, the connector is not built (DATA-4) and the owner asks BitSkins for a feed in the permission email. |

### 2.8 Market.CSGO

| Aspect | Detail |
|---|---|
| Phase | 1 (MIN-4), only if the price files are confirmed to work without a key; otherwise 2. |
| Provides | Bulk price list files: lowest ask and volume per item; a second file adds best buy order and average price per class and instance. |
| Endpoints | Believed `GET https://market.csgo.com/api/v2/prices/USD.json` and `GET https://market.csgo.com/api/v2/prices/class_instance/USD.json`. |
| Authentication | Believed none for the price files. |
| Documented limit | Believed about 5 requests per second with a key. Our interval: the first file once every 10 minutes. The second file only if the first lacks bids, once every 30 minutes. |
| Response shape | Believed `{ "success": true, "time": <unix>, "currency": "USD", "items": [ { "market_hash_name", "volume", "price" } ] }`. Mapping: `market_hash_name` → market hash name; `price` → lowest ask; `volume` → quantity; `time` → source time; `buy_order` in the second file → highest bid. |
| Currency and units | Believed decimal strings in major units. Parse with the invariant culture. |
| Terms on display | Not read; the documentation page needs JavaScript and the terms are at `https://market.csgo.com/en/static/terms`. |
| Extra caution | The marketplace is oriented to the Russian market. Displaying a public price is one question; taking affiliate money is another. The owner must check European Union sanctions and the payout route before any commercial agreement (lawyer question 6). Until then: display only, no affiliate link, no payments. |
| Risk class | 2 for data, with the sanctions note. |
| Kill switch | `Connectors:MarketCsgo:Enabled`. |
| Verification | All Verify. The page https://market.csgo.com/en/api was fetched today and contained no documentation without JavaScript. |

### 2.9 White.market

| Aspect | Detail |
|---|---|
| Phase | 0 (MIN-4). |
| Provides | A public price export: lowest price, count and a link per item. No bids, no history. |
| Endpoint | `GET https://export.white.market/v1/prices/730.json`, with its age in `730.json.meta.json`. The earlier address on `api.white.market` redirects to a server that does not answer. |
| Authentication | The documentation shows plain requests without credentials and does not mention authentication. |
| Documented limit | None stated. The file was 5 minutes old when read on 2026-12-22. Our interval: once every 15 minutes. |
| Response shape | Per item: `market_hash_name` → market hash name; `price` ("price value in USD") → lowest ask; `market_product_count` → quantity; `market_product_link` → outbound link target. Highest bid null. |
| Currency and units | United States dollars in major units, as a string (`"23.960"`). A name can have several rows, one per `paint_index` (Doppler phases): the lowest price counts. |
| Terms on display | None on the page. The file sits in the partner documentation and has an affiliate section, so it appears to be published for sites like ours. Still send the permission email. |
| Risk class | 2. |
| Kill switch | `Connectors:WhiteMarket:Enabled`. |
| Verification | Endpoint, field names and unit: Verified 2026-12-22 at https://api.white.market/docs_partner/5-skins-buy/prices.html and on the file itself (22,934 rows, 21,422 names). |

### 2.10 Steam Community Market

| Aspect | Detail |
|---|---|
| Phase | 0 (MIN-4), at the low request rate below; enabled from phase 0 and the first connector switched off on a complaint. |
| Provides | The Steam price column that visitors expect: lowest ask and listed quantity for every item. No bids and no history through the endpoints we permit. |
| Endpoint used | `GET https://steamcommunity.com/market/search/render/?appid=730&norender=1&start=<offset>&count=100&sort_column=name&sort_dir=asc&currency=1`. Undocumented. **Answers 404 since December 2026**; ING-068 replaces it with `GET https://steamcommunity.com/market/priceoverview/?appid=730&currency=1&market_hash_name=<name>` for the 800 variants with the highest listed value, at 10 requests per minute (about 2 or 3 steps of 7 names per 5-minute call, so a pass of 4 to 5 hours (estimate), inside the 6 hours a price stays current). |
| Endpoints not used | `itemordershistogram` (needs an identifier scraped from each listing page), `pricehistory` (needs a logged-in session: prohibited by DATA-4), and any inventory call made by a crawler. |
| Authentication | None. The crawler never sends a Steam session cookie and never uses the owner's Steam account. |
| Documented limit | None is published. Community reports put the ceiling near 20 requests per minute per address with blocks of several minutes: Verify by observation only, never by probing. |
| Our interval | 1 request every 15 seconds, one full pass (roughly 250 to 350 pages) every 6 hours at most. Both values in configuration. Because background work runs in steps of at most 45 seconds every 5 minutes (TECH-4), a pass takes about 7 to 10 hours in practice and resumes from its saved offset across calls. On HTTP 429 the pass stops and resumes after 30 minutes from the same offset. A page with fewer than 100 results before the reported total is retried once and then accepted. |
| Response shape | Believed `{ "success", "start", "pagesize", "total_count", "results": [ { "hash_name", "sell_listings", "sell_price", "sell_price_text", "asset_description" } ] }`. Mapping: `hash_name` → market hash name; `sell_price` → lowest ask; `sell_listings` → quantity; highest bid null. |
| Currency and units | `sell_price` is believed to be an integer in cents of the requested currency; `currency=1` is believed to be United States dollars. Never parse `sell_price_text`. The price is what the buyer pays, with Steam's fees included, so price basis is `BuyerPays`; the seller receives less (section 2.12). Verify all three in the fixture. |
| Terms on display | The Steam Subscriber Agreement (updated 10 September 2026) grants a personal, non-commercial licence, forbids commercial exploitation and forbids "scripts, bots, macros, or other non-human-controlled systems" (research-verified). There is an argument that an anonymous visitor is not bound by an account agreement; we do not rely on it. This use is tolerated across the industry and is not permitted in writing. |
| Risk class | 3 (grey). First to switch off (DATA-4). |
| Kill switch | `Connectors:SteamCommunityMarket:Enabled` and `:DisplayEnabled`. With display off, the Steam column disappears and every page, index and calculator must still work; index methodology must therefore not require Steam prices. |
| Before launch | The owner re-reads the Steam Subscriber Agreement and the Steam Web API Terms of Use and records the date (DATA-4). |
| Verification | Terms: research-verified at https://store.steampowered.com/agreement. Endpoint, parameters, shape, limits: Verify. |

**Steam Web API key (separate from the crawler).** Used only for features a signed-in visitor starts: sign-in through Steam OpenID and "value my inventory". Terms (research-verified at https://steamcommunity.com/dev/apiterms): 100,000 calls per day; the licence is personal to the key holder and the application; no implied endorsement; a privacy policy is required and must say what Steam data is stored; Valve may end access at any time. Inventory reads use the public inventory endpoint for the visitor's own public inventory only, on their request, cached for at least 15 minutes. Kill switch: `Features:InventoryValue`.

### 2.11 Exchange rates: European Central Bank

| Aspect | Detail |
|---|---|
| Phase | When the currency selector ships (DATA-7); not built before. Until then prices are stored and shown in United States dollars. |
| Provides | Daily euro reference rates for about 30 currencies, including United States dollars, Danish kroner and Chinese yuan. The Russian rouble is not included; the last rate was published on 1 March 2022. |
| Endpoints | `https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml` (latest), `eurofxref-hist-90d.xml` (last 90 days), `eurofxref-hist.xml` (full history) in the same folder. |
| Authentication and limits | None. Updated at around 16:00 Central European Time on every working day except TARGET closing days. We fetch at 16:30 and 18:30 Central European Time, and the 90-day file once at first start to seed the table. |
| Response shape | XML: `<Cube time="yyyy-MM-dd">` containing `<Cube currency="USD" rate="1.0000"/>` elements; each rate is units of that currency per one euro. Store date, currency, rate. Cross rates go through the euro. |
| Pitfalls | No rate on weekends and holidays: use the latest earlier date. Sources that quote roubles cannot be converted with this feed; such prices are not shown in converted form. The bank says the rates are "for information purposes only" and discourages use for transactions; our pages say that converted prices are indicative. |
| Terms | Free to use with the source named. The reuse wording is on the bank's "Disclaimer & Copyright" page, which was not read: Verify. Attribution text: "Exchange rates: European Central Bank euro foreign exchange reference rates." |
| Risk class | 1. |
| Kill switch | `Connectors:EuropeanCentralBank:Enabled`; when off, the last stored rates stay in use and the currency selector shows their date. |
| Verification | Verified 2026-12-16 at https://www.ecb.europa.eu/stats/policy_and_exchange_rates/euro_reference_exchange_rates/html/index.en.html (stored copy dated 2026-12-15). |

### 2.12 Marketplace fee facts for the profit calculator

**All fees live in configuration** under `Marketplaces:<Name>:Fees` (TECH-13), using the keys of `docs/06-architecture.md` section 8 (`SellerFeePercent`, `BuyerFeePercent`, `DepositFeePercent`, `WithdrawalFeePercent`, `SourceUrl`, `VerifiedOnDate`). No fee is a constant in code. The calculator shows the `VerifiedOnDate` date beside each fee. None of the figures below was confirmed on a primary source today; they are starting values from earlier knowledge. Task rule: a fee marked "Verify" may ship only after someone has read the marketplace's own fee page and filled `SourceUrl` and `VerifiedOnDate`; otherwise the calculator shows "fee not confirmed" for that marketplace. An empty percentage means that the fee is not known; 0 is written only when the marketplace's own page says there is no such fee. A fee that varies by item, tier or payment method stays empty.

| Marketplace | Seller fee | Buyer fee | Withdrawal fee | Status |
|---|---|---|---|---|
| Steam Community Market | 15 percent of the amount the seller receives is added on top (5 percent Steam fee plus 10 percent Counter-Strike 2 fee, each with a minimum of 0.01); the buyer price includes it | None on top | Not withdrawable; proceeds stay in the Steam Wallet | Verify |
| Skinport | About 8 percent, lower for high-value items | None | Bank payout; fee Verify | Verify |
| CSFloat | About 2 percent | None on the item; card deposit charge applies | Percentage on withdrawal, Verify | Verify |
| DMarket | Variable by item liquidity, roughly 2 to 10 percent | Verify | Varies by method | Verify |
| Waxpeer | Verify | Verify | Verify | Verify |
| BitSkins | About 10 percent standard, lower tiers exist | None | Varies by method | Verify |
| Market.CSGO | About 5 percent | Verify | Varies by method | Verify |
| White.market | Verify | Verify | Verify | Verify |

Calculator rule that follows from the Marketing Practices Act (section 9.1): when a comparison shows a price that excludes a known buyer fee, the row says so.

## 3. Sources explicitly excluded

| Source | Why excluded | What would change it |
|---|---|---|
| Buff163 and YouPin898 | No official API. Data sits behind a login cookie; automation breaks their terms and gets accounts banned. Login-walled data gives the operator the strongest contract and database-right position. DATA-4 names both. | A written licence from the operator, or from an aggregator that can show its own licence. |
| Steam `pricehistory` and any logged-in Steam endpoint | Needs a session cookie from a personal account; breaks the Subscriber Agreement and puts the owner's account at risk. DATA-4. | Nothing. Our own archive (DATA-1) is the history. |
| Steam `itemordershistogram` | Needs an identifier scraped from each listing's HTML page. That is scraping. | A documented Valve endpoint. |
| CSGOSKINS.GG API | Its terms (research-verified at https://csgoskins.gg/docs) forbid showing individual market prices publicly; only a self-computed aggregate may be shown. Useless for comparison tables (SEO-1). | Not wanted. |
| Pricempire API | A direct competitor with a separate API terms page that could not be read; competing public display is expected to be restricted. | Written clause allowing per-market display, permanent storage and use in indexes we sell. |
| Steamwebapi.com, SteamApis.com, CSPriceAPI, cs2.sh, SteamAnalyst API | Paid aggregators whose redistribution terms are unread, and which usually obtain Buff163 and Steam data by scraping. A contract moves that risk; it does not remove it. | The same three written clauses. Not a launch dependency. |
| Tradeit, Skinbid, GamerPay, SkinsMonkey, CS.MONEY | No public price API is known; only internal JSON. Using it is scraping. | A feed offered by the marketplace. GamerPay is a Danish company and the easiest conversation; the owner should ask. |
| SkinBaron, ShadowPay | Documented APIs exist but need an account-holder key and were not researched in depth. Not excluded in principle: deferred until after launch. | A connector task after the permission email is answered. |
| Skin-betting, case-opening, case-battle, jackpot and coin-flip sites | POS-5. Never a data source, never in a comparison table, never linked with tracking. | Nothing. |
| Futbin and Futwiz, TCGplayer scraping, the Path of Exile trade-search API, Trading Post style add-on dumps without a licence | Terms forbid it or no licence exists. | Written permission. |
| eBay Browse API for price analytics | The API licence is understood to restrict building price analytics from its data. | Use only for labelled "buy now" modules, never for indexes. |

## 4. Expansion source register (phases 4 and 5)

**Order of expansion (POS-6).** Counter-Strike 2 is a small, shrinking and contested market, so the site must not depend on it. A second vertical is piloted with 300 to 500 pages before the end of phase 1: trading cards (Magic through Scryfall, subject to its terms), with Old School RuneScape as the fallback. Those two sources are therefore needed in phase 1, not in phases 4 and 5, and section 4.1 lists what must be verified and asked before the pilot. Since the owner's decision of 2026-12-18 (POS-6), further economies are built beside the Counter-Strike 2 core in the order POS-6 now states, and the owner may reorder after gate B (EVD-5). The owner's answers to the "ask first" column are recorded in `docs/expansion/owner-permissions.md` (2026-12-18: the RuneScape wiki, Universalis, warframe.market, Path of Exile and Scryfall approved use of their data on the site); each verification task still reads the current terms.

Everything in this section is **Verify** unless marked. Each expansion task starts by reading the current terms and sending the "ask first" message where the table says so. Under DATA-5 none of these feeds may be resold raw, and several publishers are understood to forbid putting their data behind a paywall at all. Rule for the paid tier: pages built on these sources stay free; paid features on them are limited to our own alerts and our own computed history until the terms are confirmed.

| Game or field | Source and endpoint | Licence position | Ask first |
|---|---|---|---|
| Rust, Dota 2, Team Fortress 2 (Steam Community Market games) | The same `search/render` crawler with application identifiers 252490, 570 and 440; DMarket (same connector, other game identifier); Skinport `app_id` parameter where supported. | Same grey status as section 2.10. Each new game multiplies Steam requests, so each gets its own kill switch and a slower pass (every 12 hours). | Covered by the marketplace emails already sent. |
| Old School RuneScape | Wiki real-time prices: `https://prices.runescape.wiki/api/v2/osrs/latest`, `/mapping`, `/5m`, `/1h`, `/timeseries?id=&lookback=`. | Research-verified: no key; a descriptive User-Agent with contact is required and default library agents are blocked; all items in one call; do not loop per item. Wiki content is under a Creative Commons non-commercial share-alike licence, and the page is silent on commercial use of the API data. | **Yes.** Contact the maintainers (they ask users of the real-time pipeline to reach them on Discord) with template 7.2. Because this is the fallback for the phase 1 pilot, send the message in phase 0 so that an answer exists if Scryfall cannot be used; see section 4.1. |
| RuneScape 3 | Same wiki API at `/api/v2/rs`. Jagex's own catalogue endpoints exist but throttle hard and are not needed. | As above. | Same message covers both. |
| WoW Token and commodities | Blizzard Game Data API: `/data/wow/token/index`, `/data/wow/auctions/commodities`, per region, with OAuth client credentials. | Official. Advertising-supported sites use it at scale; selling access to the data is believed restricted. No history is provided: archive from the first day. | Read the developer terms; no email needed unless the paid tier touches it. |
| EVE Online | EVE Swagger Interface (ESI): `https://esi.evetech.net/markets/{region_id}/orders/`, `/markets/{region_id}/history/`, `/markets/prices/`. No authentication for public market data. | Official. Error limits apply, and a dedicated market-orders rate limit started on 24 February 2026 (blog title seen in search). The developer licence is believed to allow advertising-funded applications and to restrict charging real money for access. | Read the developer licence before any paid feature. |
| Guild Wars 2 | `https://api.guildwars2.com/v2/commerce/prices?ids=` and `/v2/commerce/listings`, 200 identifiers per call, no key. | Official; ArenaNet content terms apply. No history. | No. |
| Final Fantasy XIV | Universalis: `https://universalis.app/api/v2/{world}/{itemIds}` and `/history/`. | Community project with crowd-sourced data. Square Enix's materials licence limits commercial use of game art, so use no game icons. | Yes, a courtesy message to the Universalis maintainers about volume and advertising. |
| Path of Exile | Official developer API (registration by request; currency exchange data); poe.ninja is unofficial. | The publisher states the trade-search API is not for third-party sites. poe.ninja has no licence. | Yes, both: apply for official access; ask the poe.ninja owner before using anything of theirs. |
| Warframe | warframe.market API version 2, no key, about 3 requests per second. | Semi-official; terms unread. | Yes. |
| Team Fortress 2 pricing beyond Steam | backpack.tf (key, restrictive toward competing sites), prices.tf. | Grey to prohibited. Use Steam Community Market and DMarket only. | Only if the owner wants key prices in metal. |
| Magic: The Gathering | Scryfall bulk data: `https://api.scryfall.com/bulk-data`, daily files with dollar and euro prices. | Guidelines are believed to forbid paywalling and plain repackaging, and to treat prices as stale after 24 hours. Believed fine for free pages with added value (SEO-1), but nothing here is confirmed. First choice for the phase 1 pilot (POS-6), "subject to its terms". | Read the guidelines in phase 0, and write to Scryfall wherever they do not answer a point of section 4.1 explicitly. |
| Pokémon cards | Pokémon TCG API (pokemontcg.io), free key, includes TCGplayer and Cardmarket prices. | Now part of the paid Scrydex; TCGplayer and Cardmarket do not allow this use without written permission (`docs/expansion/sources/pokemon-cards.md`, 2026-12-22). | Blocked until there is written permission. |
| Cardmarket price guides | Daily public price-guide downloads. | European Union operator with a strong database-right position; terms unread. | **Yes, written permission before any use.** |
| PriceCharting, TCGplayer | Paid API; closed API. | Display terms unknown; closed to new developers. | Only with a contract. |

**Ranking by pages gained per unit of risk and effort (best first).**

| Rank | Source | Pages gained (order of magnitude) | Risk | Effort |
|---|---|---|---|---|
| 1 | Guild Wars 2 API | 25,000 | Low | Low |
| 2 | Old School RuneScape and RuneScape 3 wiki prices | 4,000 plus 7,000, with a year of history on day one | Low after the question is answered | Low |
| 3 | EVE Swagger Interface | 15,000 types | Low | Medium (regions, volume) |
| 4 | Rust, Dota 2, Team Fortress 2 through the existing connectors | 10,000 to 40,000 | Grey (Steam) | Very low |
| 5 | Scryfall bulk data | 100,000 printings | Low for free pages | Medium; strongest incumbents |
| 6 | Universalis | 15,000 items | Low to medium | Medium (worlds) |
| 7 | WoW Token and commodities | A few hundred pages, high search demand for the token | Low | Low |
| 8 | Warframe | A few thousand | Medium until asked | Medium (per-item calls) |
| 9 | Path of Exile | A few thousand per league | Medium | High (approval, league resets) |
| 10 | Pokémon and Cardmarket data | Large | Medium to high until permission | Medium |

This ranking shows only where each step is cheap or costly. It is not the order of delivery and it does not measure demand: by reachable search demand the demand review puts trading cards first (about 90,000 organic visits a month reachable, more than every other vertical combined) and the two RuneScape games at 10,000 to 20,000 (`docs/research/09-evidence-demand-and-traffic-model.md` section 2). POS-6 fixes the pilot and, since 2026-12-18, the order after it.

### 4.1 Pilot sources: what to verify and ask before the pilot (POS-6)

No pilot page is released until every "verify" point of the chosen source is answered from its official pages and recorded in the connector's pull request (`TermsUrl`, `TermsReviewedOnDate`), and every "ask" point has a written answer or the stated fallback has been taken. Both sources are archived from phase 0 (DATA-1) while the answers are awaited; archiving is not display.

**Page eligibility for the pilot.** The rule of PROD-5 that a page needs at least 3 marketplaces with a current price cannot apply to a single-exchange game. For those the eligibility rule is at least 30 days of history and a current price from the one official source (product specification section 2.7).

**Scryfall (Magic: The Gathering; first choice).**

Verify on Scryfall's API documentation and its data and image guidelines:

1. Whether prices from the bulk files may be displayed on a site that will carry advertising. The pilot pages carry none (no slot is enabled before phase 3), but the pilot exists to decide scaling, so the answer is needed before it starts.
2. The exact wording of the rule against paywalling. Under the rule of this section, pages built on Scryfall data stay free; confirm whether alerts, history beyond 90 days or exports on card pages would count as a paywall, and if so exclude card pages from Plus and Pro features.
3. What the rule against plain repackaging requires. SEO-1 needs each page to show something a visitor cannot get from one source; with one source that means our stored history, liquidity where available, index membership and calculations, not a restated price.
4. Price freshness. The bulk files are daily and prices are believed to be stale after 24 hours. The product specification counts a price as current for 6 hours (section 2.3 there), which a daily file cannot meet; a freshness setting per source must be decided before release (configuration, TECH-13), and the page must show the date of the price (DATA-3).
5. Whether the bulk files carry current prices only. If so, history exists only from the day our archive starts, and archiving must begin in phase 0 for pilot pages to have 30 days of history before the end of phase 1.
6. Where the prices come from. They are believed to originate with card marketplaces (TCGplayer for dollars, Cardmarket for euro), whose own terms and database rights may reach a site that republishes them through Scryfall; Cardmarket is listed above as needing written permission before any use. Confirm what Scryfall's guidelines say about this, and whether one source relaying two marketplaces is treated as one source or two for the eligibility rule (open point in the product specification, section 2.7).
7. Whether keeping a permanent price history built from the daily files, and using it in our own indexes, is allowed (DATA-1, DATA-5).
8. Request rules: the bulk-data endpoint, how often a file may be fetched, required request headers and User-Agent.
9. Card images and names: the image guidelines, the required attribution wording, and the publisher's fan content policy (Wizards of the Coast). Until verified, pilot pages use no card images.

Ask Scryfall in writing (template 7.2, adapted) wherever the guidelines do not answer points 1, 2, 6 and 7 explicitly, stating: daily bulk file only, attribution and a link on every page, pages free, and that we will not use the data if the answer is no. If the answer is no, or no answer has arrived when the pilot pages are due to be composed, switch to the fallback.

**Old School RuneScape wiki real-time prices (fallback).**

Verify on the wiki's API page and licence page:

1. The current request rules (descriptive User-Agent with contact, bulk endpoints only, no per-item loops) and the request interval the maintainers accept.
2. The licence that applies to the price data, as distinct from wiki text (the wiki's text is under a Creative Commons non-commercial share-alike licence, and the API page was silent on commercial use).
3. Whether history returned by `/timeseries` may count toward the 30-day history rule, since it is the official source's own history and not a backfill of ours.
4. The publisher's rules (Jagex) for third-party sites on item names and icons; until verified, no game icons are used.
5. That prices are shown in in-game coins. A real-money value is derived only from the official bond price, if at all, and never from gold-selling sites, which breach the game's rules (search playbook section 1.2).

Ask the maintainers with template 7.2, in phase 0: whether use on a site that will carry advertising and has a paid tier is acceptable given the non-commercial licence; whether storing the history and computing our own indexes from it is acceptable; which attribution wording they want; and which limits or endpoints they prefer. If they refuse, the site does not use the API; the official Jagex endpoints are a possible replacement (Verify) and otherwise the choice of pilot goes back to the owner, because POS-6 names no third option.

## 5. Brand and intellectual property rules

### 5.1 Words

- "Steam", "Counter-Strike", "Counter-Strike 2", "CS2" and marketplace names are used as plain words to say what a price refers to. That is referential use, which European Union trade mark law allows when it follows honest practices.
- Third-party names are never part of our own names: not in the site name, index names beyond the plain game reference ("VEI CS2 100" names the game; it does not use a logo), subdomains, social handles or the browser extension name. Never register a name such as "steam-prices".
- Never write or imply "official", "partner of Valve", "powered by Steam" or "approved by". A marketplace is called a partner only after a written agreement.
- Titles and headings lead with our own description ("AK-47 | Redline price history") and do not make a third-party mark the prominent feature of a page design.

### 5.2 Logos

- No Valve or Steam logo anywhere: not in our logo, favicon, social avatars, advertising or share images. The Steam branding guidelines (research-verified at https://partner.steamgames.com/doc/marketing/branding) allow only approved artwork, standing alone, with attribution, and never as a prominent feature of non-Valve material.
- The "Sign in through Steam" button is the one exception, using only Valve's official button artwork, unmodified.
- Marketplace logos are shown only after that marketplace has agreed in writing (the permission email asks for it). Until then, show the name as text.

### 5.3 Item images

Section 2.2 applies: hot-linked, replaceable, never in advertising, merchandise, paid files or our brand assets.

### 5.4 Footer disclaimer (exact text, on every page)

> virtualeconomyindex.com is an independent price index. It is not affiliated with, endorsed by or sponsored by Valve Corporation or any marketplace listed. Steam and Counter-Strike are trademarks or registered trademarks of Valve Corporation. All other trademarks belong to their owners. Prices come from the sources named beside them, may be delayed and are for information only.

When a new game launches, one sentence is added per publisher using that publisher's own fan-content wording where it publishes one (Jagex, CCP Games, Blizzard, ArenaNet, Square Enix: Verify each).

### 5.5 Never

1. Never copy a marketplace's descriptions, photographs, screenshots or reviews.
2. Never frame or embed a marketplace page.
3. Never present a third party's raw price list as a download or API response (DATA-5).
4. Never use a publisher's art in paid advertising.
5. Never remove or hide the source name beside a price (DATA-3).

## 6. Database right and terms-of-service exposure

### 6.1 In plain terms

A single price is a fact and nobody owns it. Two things can still make collecting prices unlawful.

1. **The database right.** European Union Directive 96/9/EC gives the maker of a database, for 15 years, the right to stop others taking or republishing all or a substantial part of it when the maker invested substantially in obtaining, verifying or presenting the contents. Repeatedly taking small parts counts too when it adds up. Denmark implements this in its Copyright Act (section 71: Verify). It protects makers based in the European Union; a maker based only in the United States, such as Valve, generally cannot claim it. Skinport, SkinBaron, Cardmarket and GamerPay can. Court decisions to know (all Verify with the lawyer): *British Horseracing Board v William Hill* (investment in creating data does not count), *Innoweb v Wegener* (a dedicated meta-search engine did infringe), *CV-Online Latvia v Melons* (infringement needs harm to the maker's ability to recover its investment).
2. **Contract.** A website's terms can forbid automated collection even where no database right exists (*Ryanair v PR Aviation*). Using a documented API inside its terms is a licence; using an undocumented endpoint against the terms is a breach. This is the Steam exposure.

Our realistic exposure: a marketplace asks us to stop, or Valve blocks our address or sends a letter. A damages claim is possible in theory and unlikely where we send that marketplace buyers.

### 6.2 Mitigations (all mandatory)

| Mitigation | How it is implemented |
|---|---|
| Permission emails | Section 7.1, sent to each phase 0 marketplace in the first week and to each later marketplace when its connector phase starts (DATA-6). Launch and display do not wait for replies. Replies are saved as PDF files in the owner's records, and `TermsReviewedOnDate` is updated and `marketplaces.permission_status` is set to `Granted` or `Refused` (`docs/07-data-model.md` section 2.2). |
| Documented endpoints only, within limits | Section 1.2. |
| Attribution | Source name beside every number (DATA-3) and on the data sources page (section 10.6). |
| Link to the source | Every marketplace row links to that item on that marketplace. We send traffic to them, which undercuts any "harm to investment" argument. |
| Removal on request | Section 7.3: `DisplayEnabled` off the same day as a credible request or refusal, before any discussion (DATA-6). |
| Only derived data sold | DATA-5. Paid exports contain our indexes and our aggregates, never one source's rows. |
| Minimal copy | We store price, quantity and time only. |
| Our own right | Our normalised archive and our indexes are a database we invested in. The terms of use (section 10.2) forbid automated extraction and license the free API with attribution. |

## 7. Email templates

The owner sends these from `partnerships@virtualeconomyindex.com` (a simply.com mailbox or alias; create it first). Text in square brackets is filled in. Keep every reply. Timing (DATA-6): template 7.1 goes to Skinport and White.market in week 1 (Steam is not asked; section 2.10), to Waxpeer, BitSkins and Market.CSGO when phase 1 starts, and to CSFloat and DMarket when phase 2 starts. Nothing waits for the answer.

### 7.1 To a marketplace: display permission and affiliate terms

> Subject: Listing [Marketplace] prices on virtualeconomyindex.com: permission and partnership
>
> Hello [name or "partnerships team"],
>
> I run virtualeconomyindex.com, an independent price index for virtual items, launching with Counter-Strike 2. We sell no items and run no marketplace. We accept no advertising or affiliate money from gambling or case-opening sites.
>
> We would like to show [Marketplace]'s lowest price and available quantity for each item, next to other marketplaces, always with your name and a direct link to the item on your site.
>
> How we collect the data: [endpoint URL], at most once every [interval], from one server, identified as "VirtualEconomyIndexBot" with a contact address. We store prices and quantities only, never seller or buyer data.
>
> Could you please confirm:
> 1. That we may display these prices publicly, with attribution and a link, on a site that carries advertising.
> 2. That we may keep the prices we collect as history and use them in our own aggregated indexes and statistics, including in paid products that contain only aggregated figures and never your raw feed.
> 3. Whether you prefer a different endpoint, a bulk price feed or a different request rate.
> 4. Whether you have an affiliate or partner programme, and its terms. All affiliate links on our site are labelled, and they never change the order of a comparison, which is by price.
> 5. Whether we may show your logo beside your name.
>
> If you would rather not be listed, tell me and we will remove your prices within 24 hours.
>
> Kind regards,
> [Owner name], virtualeconomyindex.com, Denmark
> [postal address or company registration number]

### 7.2 To a wiki price-data maintainer: commercial use question

> Subject: Using the real-time prices API on an advertising-supported site
>
> Hello,
>
> I run virtualeconomyindex.com, an independent index of virtual item prices across games. I would like to add [Old School RuneScape and RuneScape 3] using your real-time prices API, and I want to ask before I do.
>
> Planned use: the bulk endpoints only ([/latest, /mapping, /5m, /1h]), no per-item loops, at most one request per endpoint every [5 minutes], with the User-Agent "VirtualEconomyIndexBot/1.0" and a contact address. Each price is shown with credit to the wiki and a link to the wiki's page for that item.
>
> The site carries advertising and has a paid tier. The paid tier would not include your data in raw form; item pages using it stay free.
>
> My questions:
> 1. Is this use acceptable to you, given the wiki's non-commercial licence?
> 2. Is there attribution wording you would like us to use?
> 3. Are there limits or endpoints you would prefer?
>
> If the answer is no, we will not use the API. Thank you for maintaining it.
>
> [Owner name], [contact]

### 7.3 Response to a removal request

Process: (1) acknowledge the same day; (2) set `DisplayEnabled` to false for that source (and `Enabled` to false if they ask us to stop collecting) the same day (DATA-6), before any discussion; (3) record the request in the removal log; (4) only then ask what would make listing acceptable.

> Subject: Re: [their subject]: your data has been removed
>
> Hello [name],
>
> Thank you for your message. As of [date and time, Coordinated Universal Time] we have stopped displaying [Marketplace] prices on virtualeconomyindex.com [and stopped requesting data from your service]. Cached pages may take up to 24 hours to refresh.
>
> For our records, could you confirm that you are writing on behalf of [Marketplace], and tell us whether you also want previously collected prices removed from our historical statistics?
>
> We listed your prices with attribution and a link to your site, using [endpoint]. If there is a way of listing them that would suit you (a different feed, wording or request rate), we would be glad to hear it. If not, no further action is needed on your side.
>
> Kind regards,
> [Owner name]

## 8. Privacy and consent

The controller is the owner (as a sole trader or a company; the legal pages state the name, address and registration number). Supervisory authority: Datatilsynet, the Danish Data Protection Agency.

### 8.1 Personal data, lawful basis and retention

| Data | Purpose | Lawful basis (General Data Protection Regulation, article 6) | Retention |
|---|---|---|---|
| Account record: internal identifier, sign-in method, creation time | Provide the account | Contract, 6(1)(b) | Until the account is deleted; accounts unused for 24 months are deleted after a warning email 30 days before |
| Email address | Sign-in by magic link, alerts, service messages | Contract | Same as the account |
| Email address for the newsletter | Marketing email | Consent, 6(1)(a), plus the Marketing Practices Act rule on unsolicited email; separate unticked box, confirmed by a second email | Until unsubscribed; proof of consent kept 2 years after |
| Steam identifier, display name, avatar URL | Sign-in through Steam; reading the visitor's inventory | Contract | Same as the account. Display name and avatar are refreshed, not archived |
| Google account identifier and email | Sign-in | Contract | Same as the account |
| Inventory contents and inventory value history | The inventory-value feature the visitor asked for | Contract | Until the visitor disconnects the inventory or deletes the account |
| Watchlists, portfolios, alert rules | Features | Contract | Same as the account |
| Alert channels: Telegram chat identifier, Discord user identifier or webhook URL, web push subscription | Deliver alerts | Contract | Until the channel is removed; push subscriptions are deleted on the first permanent delivery failure |
| Public profile (name, inventory value, holdings) | Opt-in public pages and leaderboards | Consent | Until the visitor turns it off; the page then returns 404 within one hour |
| Subscription status and the payment provider's customer identifier | Give access to paid features | Contract | Bookkeeping records: 5 years after the end of the financial year (Danish Bookkeeping Act: Verify) |
| Server and security logs with IP address | Security, abuse prevention, debugging | Legitimate interest, 6(1)(f) | 30 days |
| Affiliate click log (`/go/` redirect): time, marketplace, item, and a hash of the address with a salt that changes daily and is never stored; no visitor identifier | Measure partnerships | Legitimate interest; no personal data when built this way | 24 months |
| Consent record: choice, time, banner version | Prove consent | Legal obligation and legitimate interest | Life of the consent plus 2 years |
| Advertising and analytics cookies | Advertising, Google Analytics | Consent only (section 8.6) | As set by the consent platform |

Rules for implementers: collect nothing else; no date of birth, no real name, no postal address (the merchant of record holds billing data). Payment card data never touches our servers. Backups (HOST-6) are made and kept by simply.com (verify for how long in the first operations task), so deleted data survives in them for that period; the privacy policy says so, and a restore must re-apply deletions from a deletion log that holds only identifiers.

### 8.2 Young visitors

Part of the audience is under 18. Accounts are offered to people aged 16 or over, stated in the terms and at sign-up (a declaration, not an identity check). Denmark's age for consenting to online services without a parent is believed to be 15 since 2024: Verify. Personalised advertising is switched off for any visitor we know to be under 18, and gambling categories are blocked for everyone (section 9.2).

### 8.3 Public profiles: the opt-in rule

A profile, inventory or portfolio is private by default. It becomes public only when the signed-in visitor turns on a clearly worded switch ("Show my profile and inventory value publicly"), which is off by default and is not part of sign-up. Public profile pages are `noindex` unless a second switch allows search engines. Turning either off takes effect within one hour. Leaderboards include opted-in profiles only. We never build pages about Steam users who have not signed in, even though their inventories are publicly readable.

### 8.4 The rights process

- Self-service in the account area: download my data (JSON), delete my account (immediate, with email confirmation), disconnect Steam, manage alerts and newsletter.
- Contact: `privacy@virtualeconomyindex.com`. Reply within one month. Identity is confirmed by signing in or by answering from the registered email address; never ask for identity documents.
- A request log (date, type, date answered) is kept for 3 years.
- A personal-data breach that poses a risk is reported to Datatilsynet within 72 hours and to affected users when the risk is high.
- The owner keeps a short record of processing activities (the table in 8.1 plus the processors in 8.5 satisfies most of it).

### 8.5 Processors and other recipients

Each needs a data processing agreement (most are accepted online) and a transfer basis when outside the European Economic Area (the European Union–United States Data Privacy Framework or standard contractual clauses: Verify per provider). A recipient is added here only when the service is actually switched on (MIN-1): Cloudflare, an error-tracking service such as Sentry, an uptime monitor or off-server backup storage are upgrades (`docs/06-architecture.md` section 13) and get a row, with their scrubbing rules, in the pull request that switches them on.

| Recipient | Role | Data |
|---|---|---|
| simply.com (hosting of the application and its web space, database, backups, DNS, mailboxes; HOST-1, HOST-3, HOST-6, HOST-8, TECH-3) | Processor | Everything the site stores: the web space, the IIS access logs with IP addresses, the database including account data once accounts exist, the backups of both, and email correspondence |
| Google Search Console (HOST-7) | Independent controller | No visitor data from us; Google's own search data about the site |
| Transactional email provider (phase 2, PROD-9; the task that builds the email sender names it and updates this row) | Processor | Email addresses, message content |
| Merchant of record (named in `docs/05-monetisation-plan.md`, MON-3) | Independent controller for the sale | Billing data, which we never hold |
| Valve (Steam sign-in; item images loaded from its network) | Independent controller | The visitor's IP address reaches Valve's image hosts on every page with item images |
| Google (sign-in, later AdSense and Analytics) | Independent or joint controller | Per consent |
| Telegram and Discord | Independent controllers | Alert content sent to the channel the visitor chose |

### 8.6 Cookie and consent duties

- The Danish Cookie Order (the national implementation of the ePrivacy rules; supervised by the Agency for Digital Government: Verify) requires prior opt-in consent before storing or reading anything on a device that is not strictly necessary. Refusing must be as easy as accepting, nothing is pre-ticked, and consent can be withdrawn at any time from a footer link.
- Strictly necessary, no consent needed: the session cookie, the anti-forgery cookie, the currency cookie (URL-3), the theme preference and the consent record itself. The first-party page-view counter sets no cookie and stores no address (HOST-7).
- Consent needed: Google Analytics, every advertising tag, and any embedded third-party player.
- Verified 2026-12-22 in the [joint guidance of Digitaliseringsstyrelsen and Datatilsynet](https://digst.dk/media/oy1btb02/faellesvejledning-med-datatilsynet.pdf) (May 2025): consent is needed for visit statistics, the rules are technology-neutral, and declining must be as visible as accepting. Statistics kept in browser storage are therefore treated like cookies here.
- Google Analytics uses the site's own cookie choice (MON-6, 2026-12-22). Before the first advertising tag, MON-6 applies in full: a consent management platform certified by Google with Consent Mode version 2, default denied, is live before the first advertising tag loads. The choice of platform and its configuration are in `docs/05-monetisation-plan.md`. Verify the Transparency and Consent Framework version Google requires on the day of the AdSense application.

### 8.7 What the privacy policy must contain

Controller identity and contact; each purpose with its lawful basis (table 8.1); the legitimate interests relied on; recipients (table 8.5) and transfers outside the European Economic Area; retention periods including backups; the rights (access, correction, deletion, restriction, portability, objection, withdrawal of consent) and how to use them; the right to complain to Datatilsynet; whether providing data is required; the statement that there is no automated decision-making with legal effect; exactly which Steam data we store (required by the Steam Web API terms); the note that item images load from Valve's servers; the minimum age; the date of the last change.

## 9. Danish and European Union rules that apply

### 9.1 Marketing labelling

- The Danish Marketing Practices Act bans hidden advertising: commercial intent must be clear (section number: Verify). The Consumer Ombudsman enforces it actively.
- Every affiliate link carries its label at the link, before the click: "Affiliate link" with a tooltip "We may earn a commission. This does not affect the order of results." On a Danish-language page the label is "Reklame" or "Annonce". A footer notice alone is not enough. Sponsored articles carry "Sponsored" above the headline.
- Ranking transparency (European Union consumer law after the Omnibus Directive: Verify): comparison tables state the main ranking parameter ("sorted by lowest total price, buyer fee included", PROD-1) and mark any paid placement. MON-5 already forbids paid ordering.
- No misleading comparisons: state whether a price includes buyer fees (section 2.12) and show the observation time (DATA-3).
- Extra restraint in marketing aimed at under-18s: no pressure wording such as "buy now before it rises".

### 9.2 Gambling advertising (POS-5)

Enforcement facts from the research:

- Offering gambling to people in Denmark needs a Danish licence; skins count as stakes and prizes with economic value. In 2019 the gambling authority Spillemyndigheden obtained a Copenhagen City Court order for internet providers to block 25 sites, 15 of them skin-betting sites (research-verified). A single order in February 2024 covered 83 illegal operators (headline only).
- Advertising unlicensed gambling is itself a criminal offence under the Gambling Act (section 59; subsection Verify). In November 2023 an individual was fined 100,000 Danish kroner, 50,000 per website, for advertising unlicensed games on two websites (research-verified).
- Case-opening sites fit the same analysis (stake, chance, prize with value) and none is known to hold a Danish licence. Language and target country do not help an operator established in Denmark.
- In 2025 Valve banned skin-gambling and case-opening sponsors from Counter-Strike 2 tournaments (headlines).

Rules: no advertising, affiliate links, sponsored content, "best case sites" pages or comparison-table rows for such sites. Block the gambling and gambling-like categories in every advertising network console and review the blocked-advertiser list monthly. User-submitted text, when it exists, is filtered for such links. Coverage of Valve's own in-game containers (contents, odds, expected value) is factual information; keep it free of encouragement. The owner asks Spillemyndigheden in writing whether expected-value pages for in-game cases raise any concern (lawyer question 1).

### 9.3 Digital Services Act at our size

With accounts but no public user content, the site has few duties. Once public profiles or comments exist it is a hosting service and an online platform. Micro and small enterprises (under 50 staff and 10 million euro turnover) are exempt from most platform-specific duties (Verify). What still applies and is built in phase 2:

1. A single electronic contact point for authorities and users, on `/contact/`.
2. Terms that explain what content is not allowed and how moderation works.
3. A "report this" link on every public profile and any user content (notice and action).
4. A statement of reasons by email when content is removed or an account restricted.
5. Reporting suspected serious crime threatening life or safety to the police.
6. Telling the authority our user numbers on request. The Danish coordinator is the Competition and Consumer Authority (Verify).

### 9.4 Accessibility law

The European Accessibility Act applies from 28 June 2025 to consumer e-commerce services, among others. Microenterprises that provide services (fewer than 10 people and at most 2 million euro turnover or balance sheet) are exempt (Verify against the Danish implementing act). Position: we are exempt in law, we build to the Web Content Accessibility Guidelines 2.2 level AA anyway (it also serves TECH-2 and search), and we publish an accessibility statement (section 10.5). Re-check if the business grows past the thresholds.

### 9.5 Consumer rules for subscriptions

The merchant of record is the seller (MON-3), but the offer is ours and must be lawful:

- Before purchase: total price including value added tax, billing period, renewal terms and how to cancel, shown next to the buy button.
- 14-day right of withdrawal for distance contracts. Immediate access to digital content needs the buyer's express consent and acknowledgement that the right is lost; confirm that the merchant of record's checkout collects it.
- Cancelling must be as easy as subscribing: one link in the account area. Danish law limits how long a consumer can be bound to a running subscription, and a European Union rule requiring an online withdrawal function has applied since 19 June 2026 (both Verify).
- Renewal reminders for annual plans; no pre-ticked extras; no price increase without notice.

### 9.6 Value added tax

See `docs/05-monetisation-plan.md`. Summary: the merchant of record charges and remits consumer value added tax. The owner still registers for Danish value added tax when turnover passes 50,000 Danish kroner (Verify), reports reverse-charge purchases and sales with foreign businesses (Google Ireland, affiliate networks), and keeps the books. Confirm with an accountant.

### 9.7 Financial-content disclaimer

Skins are not financial instruments and not regulated crypto-assets unless tokenised, so no financial licence is needed for price data or commentary (Verify with the lawyer). General law still forbids misleading claims.

Exact text, shown on index, movers, statistics, calculator and inventory-value pages:

> Informational only, not financial, investment or tax advice. Virtual items are not regulated financial instruments; they can lose all value and the publisher of the game can change or remove them at any time. Past prices do not indicate future prices.

Wording rules: never "guaranteed", "risk-free", "safe investment" or "returns". Prefer "index", "price history", "market data". Never call an index a benchmark for a financial product. An author who holds an item they write about says so. Nobody is paid to talk up an item. Crypto-assets are out of scope; adding them requires a new legal review.

## 10. Required legal pages

The URL scheme in the decisions file provides `/legal/{privacy|terms|cookies|affiliate-disclosure|accessibility}/`. The two further pages needed here fit existing sections: the data sources page at `/methodology/data-sources/`, and removal requests as a section of that page with a form on `/contact/`. All legal pages are indexable, linked from the footer, dated, and written in plain English. A lawyer reviews privacy and terms before launch.

| Page | Outline |
|---|---|
| 10.1 Privacy `/legal/privacy/` | The content list in section 8.7, in that order, with the tables of 8.1 and 8.5 in reader-friendly form. |
| 10.2 Terms of use `/legal/terms/` | Who we are; the service is information only (the disclaimer of 9.7); no warranty of accuracy, prices may be delayed or wrong; accounts (age 16, one person, security); acceptable use, including no automated extraction outside the public API; data licence (free API and embeds need attribution; personal use of pages; no resale); subscriptions (reference to the merchant of record, renewal, cancelling, withdrawal); user content and moderation rules, reports, statements of reasons (9.3); third-party links and trademarks (5.4); liability within what Danish consumer law allows; Danish law and courts, without removing a consumer's home-country protections; changes and contact. |
| 10.3 Cookies `/legal/cookies/` | What is stored and why, in a table (name, purpose, duration, provider, necessary or consent); how to change the choice (a button that reopens the consent dialog); the statement that analytics before consent uses no cookies. Before advertising starts, the page truthfully lists only the necessary cookies. |
| 10.4 Affiliate disclosure `/legal/affiliate-disclosure/` | How the site earns money (advertising, labelled affiliate links, subscriptions, data products); the list of marketplaces with which a paid relationship exists, kept current; the promise that order is by price and never bought (MON-5); the gambling exclusion (POS-5); how sponsored content is labelled; editorial independence and author holdings. |
| 10.5 Accessibility statement `/legal/accessibility/` | The target standard (Web Content Accessibility Guidelines 2.2 level AA); what was tested and when; known gaps (the interactive chart, with the server-drawn chart and data table as the alternative); how to report a problem and the response time; the legal position in section 9.4. |
| 10.6 Data sources and attribution `/methodology/data-sources/` | A table generated from configuration: source, what we take, how often, attribution text, link, date the terms were read; the User-Agent string and what our crawler does and does not do; credits (ByMykel CSGO-API under its MIT licence, European Central Bank, TradingView Lightweight Charts per TECH-7); the trademark notice; then the removal section below. |
| 10.7 Removal requests (section of 10.6, form on `/contact/`) | Who can ask (a source, a rights holder, a person whose data appears); the address `data@virtualeconomyindex.com`; what to include; our commitment: acknowledgement within one working day, display off the same day for a credible request from the source (DATA-6); how personal-data requests are routed to the privacy process. |

## 11. Risks and open questions

### 11.1 Risk register

The owner of every risk is the site owner; "who acts" names who makes the change.

| # | Risk | Likelihood | Impact | Mitigation | Who acts | Trigger for action |
|---|---|---|---|---|---|---|
| 1 | Valve objects to the Steam Community Market crawl or blocks our address | Medium | Medium: the Steam column is lost | Low rate, kill switch, no page depends on it | Owner flips the switch | Any message from Valve; three days of continuous HTTP 429 or 403 |
| 2 | Valve objects to item images | Low | Medium | Hot-link only; `Images:Mode` to `Placeholder` | Owner | Any request from Valve |
| 3 | A marketplace refuses or withdraws permission | Medium | Low per source | Templates 7.1 and 7.3; many sources | Owner | Refusal or complaint: display off the same day (DATA-6) |
| 4 | A marketplace claims breach of terms or database right | Low | Medium to high | Section 6.2 in full; written permissions on file | Owner, then lawyer | Any letter mentioning legal action |
| 5 | An undocumented or changed endpoint breaks a connector, or wrong units produce wrong prices | High | Medium: trust | Fixtures, unit pinning tests, a plausibility check that rejects a price more than ten times or less than one tenth of the cross-market median, staleness shown on the page | Coding task; the owner sees it on `/owner/status/` (HOST-7) | A source with no successful poll for 3 intervals; rejection rate above 5 percent |
| 6 | Gambling advertising slips in through an advertising network or user content | Medium | High: criminal exposure, loss of the network | Category blocks, monthly review, link filter | Owner | Any sighting: block the same day and record it |
| 7 | Personal-data breach or mishandled rights request | Low | High | Data minimisation, no third-party telemetry, logs without email addresses or tokens, self-service export and delete, backups held by simply.com and reachable only through the owner's control panel account | Owner | Breach: the 72-hour clock starts |
| 8 | Advertising loads before consent | Medium | High: fines, loss of AdSense | MON-6; an end-to-end test asserting that no third-party request occurs before consent | Coding task and owner | Test failure blocks the release |
| 9 | Hidden-advertising complaint about affiliate links | Low | Medium | Label at the link; disclosure page; neutral ordering | Coding task | Any unlabelled affiliate link found in review |
| 10 | The paid tier breaches a publisher's data terms (expansion games) | Medium | Medium | Section 4 rule: those pages stay free until the terms are read | Owner | Before each expansion game's paid feature, and before the pilot for its source |
| 11 | Sanctions or payment exposure through a Russian-oriented marketplace | Low | High | Display only, no money, until legal advice | Owner | Before any agreement with Market.CSGO |
| 12 | Scryfall's terms or the wiki maintainers do not allow our use, so the second-vertical pilot of phase 1 has no source | Medium | High for the pilot (POS-6) and so for gate B | Read and ask in phase 0 (section 4.1, template 7.2); Old School RuneScape as the fallback for Scryfall; official Jagex endpoints as a fallback for the wiki (Verify) | Owner | The guidelines as read; their replies; no reply when the pilot pages are due to be composed |
| 13 | A content claim is read as investment advice, or misleads minors | Low | Medium | Disclaimer and wording rules of 9.7 | Content tasks | A complaint, or wording found in review |
| 14 | A "Verify" fact in this document is wrong and gets built on | High | Low to medium | Section 0 rule: the first dependent task confirms and corrects it | Every task | At task start |

### 11.2 Questions for a lawyer or authority before launch

1. To Spillemyndigheden, in writing: do factual pages on the contents, odds and expected value of Valve's in-game containers, with no links to third-party case-opening sites, raise any concern under the Gambling Act? What is the exact advertising provision and its reach?
2. To a Danish lawyer: is low-rate, anonymous collection from Steam Community Market public endpoints, shown with attribution, defensible given the Steam Subscriber Agreement, and what is the realistic worst case?
3. Does hot-linking item images change the copyright position compared with hosting copies, and may our generated share images include item art?
4. Do the Danish catalogue rule and the database right reach our use of each European Union marketplace's documented API absent written permission, and is the permission wording in template 7.1 sufficient as a licence?
5. Review of the privacy policy and terms of use, including the minimum age, the Danish age of digital consent and the liability clause.
6. May we display prices from, and later accept affiliate payments from, a marketplace oriented to the Russian market, under current European Union sanctions?
7. Confirmation that skins commentary and named indexes need no financial licence, and whether the word "index" carries any benchmark-regulation risk.
8. To an accountant: timing of value added tax registration, treatment of the merchant-of-record contract, and reverse-charge reporting.
9. The Digital Services Act and European Accessibility Act exemptions at our size, and the Danish subscription-cancellation rules as they apply through a merchant of record.
10. Whether selling aggregated indexes that include data from a source which only permitted "display" needs wider wording in that permission.

## 12. Pre-launch compliance checklist

**Data sources**
- [ ] Mailboxes `data@`, `partnerships@` and `privacy@virtualeconomyindex.com` exist and are read.
- [ ] Permission email 7.1 sent to Skinport and White.market in week 1 (launch does not wait for replies, DATA-6); to Waxpeer, BitSkins and Market.CSGO when phase 1 starts; to CSFloat and DMarket when phase 2 starts; send dates and replies recorded.
- [ ] Each phase 0 connector (and later each connector when its phase starts) has a committed fixture, a unit-pinning test, `TermsUrl` and `TermsReviewedOnDate` filled, and no remaining "Verify" in its subsection of this document.
- [ ] Each kill switch (`Enabled` and `DisplayEnabled`) has been tested locally with the sample data and by an integration test: pages still render with the source off.
- [ ] The Steam column can be switched off without breaking any page, index or calculator.
- [ ] Steam Subscriber Agreement and Steam Web API Terms of Use re-read; date recorded (DATA-4).
- [ ] No connector stores seller or buyer data; fixtures contain none.
- [ ] Every marketplace fee in configuration has `SourceUrl` and `VerifiedOnDate`, or the calculator shows "fee not confirmed".
- [ ] No paid export or API response reproduces a single source's raw rows (DATA-5).
- [ ] Second-vertical pilot (POS-6): every "verify" point of section 4.1 answered and recorded for the chosen source; the question to Scryfall or to the wiki maintainers sent in phase 0 and the reply filed; the eligibility and freshness points raised in section 4.1 decided before any pilot page is released.

**Brand and content**
- [ ] Footer disclaimer (5.4) on every page; financial disclaimer (9.7) on the listed page types.
- [ ] No Valve, Steam or unapproved marketplace logo anywhere; the sign-in button uses official artwork.
- [ ] `Images:Mode` switch tested with `Placeholder`.
- [ ] Source name and observation time beside every price (DATA-3).

**Legal pages**
- [ ] Privacy, terms, cookies, affiliate disclosure, accessibility and data sources pages published, dated and linked in the footer; privacy and terms reviewed by a lawyer.
- [ ] The controller's legal name, address and registration number appear on the legal and contact pages.

**Privacy**
- [ ] Data processing agreements accepted with the server hosting provider and simply.com; later, with each processor of section 8.5 when its service is switched on (email provider in phase 2).
- [ ] Account export and deletion work end to end; the deletion log is re-applied after a test restore.
- [ ] Public profile switch is off by default and separate from sign-up; the newsletter box is unticked and confirmed by a second email.
- [ ] No cookie other than the strictly necessary ones is set before consent (automated test).
- [ ] Record of processing activities and breach procedure written down.

**Marketing and advertising**
- [ ] Every affiliate link is labelled at the link and goes through the `/go/` redirect; comparison order is by price.
- [ ] Gambling and gambling-like categories blocked in every advertising console before the first advertisement is served.
- [ ] Consent management platform live and tested before any advertising or Google Analytics tag (MON-6).
- [ ] No gambling, case-opening or skin-betting site appears in any table, link or advertisement (POS-5).

**Questions**
- [ ] Questions 1, 2, 5 and 8 of section 11.2 answered in writing; the rest scheduled before the feature they concern.
